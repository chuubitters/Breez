using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;

// =====================================================================
// เชื่อมต่อ Breath Gadget (ESP32) ผ่าน Bluetooth LE — ใช้บน iPhone
//   • สร้างตัวเองอัตโนมัติตอนเปิดแอป (ไม่ต้องวางใน scene)
//   • ค้นหาเครื่องชื่อ "Breez" แล้วเชื่อมต่อเอง หลุดแล้วต่อใหม่เอง
//   • ข้อความจากบอร์ดส่งต่อให้ BreathReceiver ทุกตัว (เหมือนมาจากสาย USB)
//   • DeviceService.SendToGadget จะส่งทาง BLE เมื่อเชื่อมต่ออยู่
// บน Mac/Windows ยังใช้สาย USB (Ardity) เหมือนเดิม
// =====================================================================
public class BleGadget : MonoBehaviour
{
    public static BleGadget Instance { get; private set; }
    public static bool Connected { get; private set; }
    /// <summary>off | unauthorized | scanning | connecting | connected | disconnected</summary>
    public static string State { get; private set; } = "idle";
    public static string DeviceName { get; private set; } = "";

    public static event System.Action<string> StateChanged;

    public static bool Supported => Application.platform == RuntimePlatform.IPhonePlayer;

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void BreezBLE_Start(string listener);
    [DllImport("__Internal")] static extern void BreezBLE_Stop();
    [DllImport("__Internal")] static extern void BreezBLE_Send(string line);
#else
    static void BreezBLE_Start(string listener) { }
    static void BreezBLE_Stop() { }
    static void BreezBLE_Send(string line) { }
#endif

    BreathReceiver own;                                   // ตัวรับถาวร (รับ Quick Session/แบตได้ทุกหน้า)
    readonly List<BreathReceiver> receivers = new List<BreathReceiver>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Supported || Instance != null) return;
        var go = new GameObject("BreezBLE");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<BleGadget>();
    }

    void Awake()
    {
        own = gameObject.AddComponent<BreathReceiver>();
        SceneManager.sceneLoaded += OnSceneLoaded;
        DisableSerial();
        RefreshReceivers();
    }

    void Start() => BreezBLE_Start(gameObject.name);

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Instance == this) { BreezBLE_Stop(); Instance = null; }
    }

    void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        DisableSerial();
        RefreshReceivers();
    }

    // บน iPhone ไม่มีสาย USB => ปิด Ardity ไม่ให้พยายามเปิดพอร์ตซ้ำๆ
    static void DisableSerial()
    {
        foreach (var mb in FindObjectsOfType<MonoBehaviour>())
            if (mb != null && mb.GetType().Name == "SerialController") mb.enabled = false;
    }

    void RefreshReceivers()
    {
        receivers.Clear();
        foreach (var r in FindObjectsOfType<BreathReceiver>(true)) if (r != null && r != own) receivers.Add(r);
    }

    public static bool Send(string line)
    {
        if (!Connected) return false;
        BreezBLE_Send(line);
        return true;
    }

    // ---------------- เรียกจาก native (UnitySendMessage) ----------------
    void OnBleLine(string line)
    {
        if (string.IsNullOrEmpty(line) || line[0] == '#') return;
        own.OnMessageArrived(line);
        bool stale = false;
        foreach (var r in receivers)
        {
            if (r == null) { stale = true; continue; }
            if (r.isActiveAndEnabled) r.OnMessageArrived(line);
        }
        if (stale) RefreshReceivers();
    }

    void OnBleState(string state)
    {
        bool wasConnected = Connected;
        if (state.StartsWith("connected"))
        {
            int colon = state.IndexOf(':');
            DeviceName = colon >= 0 ? state.Substring(colon + 1) : "Breez";
            State = "connected";
            Connected = true;
        }
        else
        {
            State = state;
            Connected = false;
        }

        DeviceService.SetBleConnected(Connected);
        Debug.Log("[Breez] BLE: " + state);

        if (Connected && !wasConnected) BreathReceiver.OnGadgetConnected();
        if (!Connected && wasConnected)
        {
            // หลุด => ไม่ให้ค่าแรงเป่าค้าง (ผึ้งลอยค้าง)
            own.breathLevel = 0;
            foreach (var r in receivers) if (r != null) r.breathLevel = 0;
        }
        StateChanged?.Invoke(State);
    }
}
