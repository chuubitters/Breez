// =====================================================================
// ให้เกมมีเสียงบน iPhone แม้เปิดสวิตช์ปิดเสียงข้างเครื่องอยู่
// ค่าเริ่มต้นของ Unity (Ambient) จะเงียบตามสวิตช์ => เปลี่ยนเป็น Playback เหมือนแอปเพลง/วิดีโอ
// MixWithOthers: ไม่ไปหยุดเพลงที่ผู้เล่นเปิดจากแอปอื่น
// =====================================================================
#import <AVFoundation/AVFoundation.h>

extern "C" void BreezAudio_UsePlayback()
{
    AVAudioSession *s = [AVAudioSession sharedInstance];
    NSError *err = nil;
    if (![s.category isEqualToString:AVAudioSessionCategoryPlayback])
        [s setCategory:AVAudioSessionCategoryPlayback withOptions:AVAudioSessionCategoryOptionMixWithOthers error:&err];
    if (err == nil) [s setActive:YES error:&err];
    if (err != nil) NSLog(@"[Breez] audio session: %@", err);
}
