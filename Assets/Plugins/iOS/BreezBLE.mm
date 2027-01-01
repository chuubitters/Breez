// =====================================================================
// Breez BLE — เชื่อมต่อ Breath Gadget (ESP32) ผ่าน Bluetooth LE บน iPhone
// ใช้ Nordic UART Service: รับ/ส่งข้อความทีละบรรทัดเหมือนสาย USB
// เรียกจาก C# (BleGadget.cs) และตอบกลับด้วย UnitySendMessage:
//   OnBleLine(<บรรทัด>)      ข้อความจากบอร์ด เช่น "57", "BAT:85", "QS:LOG,..."
//   OnBleState(<สถานะ>)      off | unauthorized | scanning | connecting | connected:<ชื่อ> | disconnected
// =====================================================================
#import <Foundation/Foundation.h>
#import <CoreBluetooth/CoreBluetooth.h>

extern "C" void UnitySendMessage(const char *obj, const char *method, const char *msg);

static NSString *const kService = @"6E400001-B5A3-F393-E0A9-E50E24DCCA9E";
static NSString *const kRx      = @"6E400002-B5A3-F393-E0A9-E50E24DCCA9E";   // เขียนไปบอร์ด
static NSString *const kTx      = @"6E400003-B5A3-F393-E0A9-E50E24DCCA9E";   // บอร์ดแจ้งมา

@interface BreezBLE : NSObject <CBCentralManagerDelegate, CBPeripheralDelegate>
@property (nonatomic, strong) CBCentralManager *central;
@property (nonatomic, strong) CBPeripheral *peripheral;
@property (nonatomic, strong) CBCharacteristic *rx;
@property (nonatomic, strong) NSMutableData *buffer;
@property (nonatomic, copy) NSString *listener;
@property (nonatomic) BOOL wanted;
@end

@implementation BreezBLE

+ (instancetype)shared
{
    static BreezBLE *inst;
    static dispatch_once_t once;
    dispatch_once(&once, ^{ inst = [BreezBLE new]; });
    return inst;
}

- (void)emit:(const char *)method text:(NSString *)text
{
    if (self.listener.length == 0) return;
    UnitySendMessage(self.listener.UTF8String, method, text.UTF8String ?: "");
}

- (void)startWithListener:(NSString *)listener
{
    self.listener = listener;
    self.wanted = YES;
    self.buffer = [NSMutableData data];
    if (self.central == nil)
        self.central = [[CBCentralManager alloc] initWithDelegate:self queue:nil];   // main queue
    else
        [self scan];
}

- (void)stop
{
    self.wanted = NO;
    if (self.central.isScanning) [self.central stopScan];
    if (self.peripheral) [self.central cancelPeripheralConnection:self.peripheral];
}

- (void)scan
{
    if (!self.wanted || self.central.state != CBManagerStatePoweredOn || self.peripheral != nil) return;
    CBUUID *svc = [CBUUID UUIDWithString:kService];

    // เครื่องที่เคยต่อไว้ (ถ้าระบบยังเชื่อมต่ออยู่) => ต่อได้เลยไม่ต้องสแกน
    NSArray<CBPeripheral *> *already = [self.central retrieveConnectedPeripheralsWithServices:@[svc]];
    if (already.count > 0) { [self connect:already.firstObject]; return; }

    [self emit:"OnBleState" text:@"scanning"];
    [self.central scanForPeripheralsWithServices:@[svc] options:@{ CBCentralManagerScanOptionAllowDuplicatesKey: @NO }];
}

- (void)connect:(CBPeripheral *)p
{
    if (self.central.isScanning) [self.central stopScan];
    self.peripheral = p;
    p.delegate = self;
    [self emit:"OnBleState" text:@"connecting"];
    [self.central connectPeripheral:p options:nil];
}

- (void)retryLater
{
    self.peripheral = nil;
    self.rx = nil;
    [self.buffer setLength:0];
    if (!self.wanted) return;
    dispatch_after(dispatch_time(DISPATCH_TIME_NOW, (int64_t)(1.0 * NSEC_PER_SEC)), dispatch_get_main_queue(), ^{ [self scan]; });
}

// ---------------- CBCentralManagerDelegate ----------------
- (void)centralManagerDidUpdateState:(CBCentralManager *)central
{
    switch (central.state)
    {
        case CBManagerStatePoweredOn: [self scan]; break;
        case CBManagerStateUnauthorized: [self emit:"OnBleState" text:@"unauthorized"]; break;
        default:
            self.peripheral = nil;
            [self emit:"OnBleState" text:@"off"];
            break;
    }
}

- (void)centralManager:(CBCentralManager *)central didDiscoverPeripheral:(CBPeripheral *)peripheral
     advertisementData:(NSDictionary<NSString *, id> *)advertisementData RSSI:(NSNumber *)RSSI
{
    if (self.peripheral != nil) return;
    [self connect:peripheral];   // ต่อเครื่อง Breez เครื่องแรกที่เจอ
}

- (void)centralManager:(CBCentralManager *)central didConnectPeripheral:(CBPeripheral *)peripheral
{
    [peripheral discoverServices:@[[CBUUID UUIDWithString:kService]]];
}

- (void)centralManager:(CBCentralManager *)central didFailToConnectPeripheral:(CBPeripheral *)peripheral error:(NSError *)error
{
    [self emit:"OnBleState" text:@"disconnected"];
    [self retryLater];
}

- (void)centralManager:(CBCentralManager *)central didDisconnectPeripheral:(CBPeripheral *)peripheral error:(NSError *)error
{
    [self emit:"OnBleState" text:@"disconnected"];
    [self retryLater];
}

// ---------------- CBPeripheralDelegate ----------------
- (void)peripheral:(CBPeripheral *)peripheral didDiscoverServices:(NSError *)error
{
    for (CBService *s in peripheral.services)
        if ([s.UUID isEqual:[CBUUID UUIDWithString:kService]])
            [peripheral discoverCharacteristics:@[[CBUUID UUIDWithString:kRx], [CBUUID UUIDWithString:kTx]] forService:s];
}

- (void)peripheral:(CBPeripheral *)peripheral didDiscoverCharacteristicsForService:(CBService *)service error:(NSError *)error
{
    for (CBCharacteristic *c in service.characteristics)
    {
        if ([c.UUID isEqual:[CBUUID UUIDWithString:kRx]]) self.rx = c;
        if ([c.UUID isEqual:[CBUUID UUIDWithString:kTx]]) [peripheral setNotifyValue:YES forCharacteristic:c];
    }
}

- (void)peripheral:(CBPeripheral *)peripheral didUpdateNotificationStateForCharacteristic:(CBCharacteristic *)c error:(NSError *)error
{
    if (c.isNotifying)
        [self emit:"OnBleState" text:[@"connected:" stringByAppendingString:peripheral.name ?: @"Breez"]];
}

- (void)peripheral:(CBPeripheral *)peripheral didUpdateValueForCharacteristic:(CBCharacteristic *)c error:(NSError *)error
{
    if (c.value.length == 0) return;
    [self.buffer appendData:c.value];

    // ตัดเป็นบรรทัดด้วย \n (บอร์ดส่งทีละ 20 ไบต์ บรรทัดยาวจะมาหลายก้อน)
    const uint8_t *bytes = (const uint8_t *)self.buffer.bytes;
    NSUInteger start = 0, n = self.buffer.length;
    for (NSUInteger i = 0; i < n; i++)
    {
        if (bytes[i] != '\n') continue;
        NSUInteger len = i - start;
        if (len > 0 && bytes[i - 1] == '\r') len--;
        if (len > 0)
        {
            NSString *line = [[NSString alloc] initWithBytes:bytes + start length:len encoding:NSUTF8StringEncoding];
            if (line) [self emit:"OnBleLine" text:line];
        }
        start = i + 1;
    }
    if (start > 0) [self.buffer replaceBytesInRange:NSMakeRange(0, start) withBytes:NULL length:0];
    if (self.buffer.length > 512) [self.buffer setLength:0];   // กันขยะสะสม
}

- (void)send:(NSString *)line
{
    if (self.peripheral == nil || self.rx == nil) return;
    NSData *data = [[line stringByAppendingString:@"\n"] dataUsingEncoding:NSUTF8StringEncoding];
    BOOL noResp = (self.rx.properties & CBCharacteristicPropertyWriteWithoutResponse) != 0;
    CBCharacteristicWriteType type = noResp ? CBCharacteristicWriteWithoutResponse : CBCharacteristicWriteWithResponse;
    NSUInteger chunk = MAX((NSUInteger)20, [self.peripheral maximumWriteValueLengthForType:type]);
    for (NSUInteger i = 0; i < data.length; i += chunk)
    {
        NSData *part = [data subdataWithRange:NSMakeRange(i, MIN(chunk, data.length - i))];
        [self.peripheral writeValue:part forCharacteristic:self.rx type:type];
    }
}

@end

// ---------------- เรียกจาก C# ----------------
extern "C"
{
    void BreezBLE_Start(const char *listener)
    {
        NSString *name = [NSString stringWithUTF8String:listener ?: ""];
        dispatch_async(dispatch_get_main_queue(), ^{ [[BreezBLE shared] startWithListener:name]; });
    }

    void BreezBLE_Stop()
    {
        dispatch_async(dispatch_get_main_queue(), ^{ [[BreezBLE shared] stop]; });
    }

    void BreezBLE_Send(const char *line)
    {
        NSString *s = [NSString stringWithUTF8String:line ?: ""];
        dispatch_async(dispatch_get_main_queue(), ^{ [[BreezBLE shared] send:s]; });
    }
}
