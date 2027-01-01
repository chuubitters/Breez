using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// เข้าเกมที่ต้องเป่าโดยยังไม่ได้ต่อเครื่อง => บอกก่อน พร้อมวิธีต่อ
//   ต่อติดเมื่อไรเข้าเกมให้เอง / เลือก "เล่นต่อเลย" ได้ (จะไม่ถามอีกจนกว่าจะปิดแอป)
// =====================================================================
public class GadgetGate : MonoBehaviour
{
    static readonly string[] BreathScenes = { "BreathFocus", "PowerRelease", "CalmFlow", "Rainy Forest", "Windy Mountain" };
    static bool skipped;
    static GadgetGate open;

    /// <summary>เครื่องต่ออยู่ตอนนี้ (สาย USB หรือ Bluetooth)</summary>
    public static bool Connected => DeviceService.StatusNow == "connected";

    public static bool ShouldAsk(string scene) => !skipped && !Connected && Array.IndexOf(BreathScenes, scene) >= 0;

    /// <summary>บอกวิธีต่อเครื่องตามสถานการณ์</summary>
    public static string Hint()
    {
        if (!BleGadget.Supported) return "เปิดเครื่อง แล้วเสียบสาย USB เข้ากับคอมพิวเตอร์";
        switch (BleGadget.State)
        {
            case "off": return "เปิด Bluetooth ในโทรศัพท์ก่อน";
            case "unauthorized": return "อนุญาต Bluetooth ให้ Breez ในการตั้งค่าของโทรศัพท์";
            default: return "เปิดเครื่อง แล้ววางไว้ใกล้โทรศัพท์";
        }
    }

    public static string StatusText => Connected ? "เชื่อมต่อแล้ว" : "กำลังค้นหาเครื่อง...";

    BreezOverlay ui;
    TMP_Text hint, status;
    Image pill;
    Action proceed;
    float connectedFor;
    bool done;

    public static void Show(Action proceed)
    {
        if (open != null) return;
        var ui = BreezOverlay.Create("GadgetGate", 1060, 640);
        open = ui.gameObject.AddComponent<GadgetGate>();
        open.ui = ui;
        open.proceed = proceed;
        open.Build();
    }

    void Build()
    {
        var c = ui.Card;
        ui.Label(c, "Title", "ยังไม่ได้ต่อ Breath Gadget", true, BreezStyle.Title, BreezStyle.Ink, 0, 220, 980, 90);
        ui.Label(c, "Body", "เกมนี้เล่นด้วยการเป่าลมใส่เครื่อง", false, BreezStyle.Body, BreezStyle.Ink, 0, 130, 980, 56);
        hint = ui.Label(c, "Hint", "", false, BreezStyle.Body, BreezStyle.Ink, 0, 74, 980, 56);
        pill = BreezStyle.Box(c, "StatusPill", BreezStyle.PinkSoft, 0, -30, 480, 76);
        status = ui.Label(pill.transform, "Status", "", true, BreezStyle.Small, BreezStyle.PinkInk, 0, 0, 440, 60);
        ui.Button("กลับไปก่อน", false, -236, -206, 440, () => Finish(false));
        ui.Button("เล่นต่อเลย", true, 236, -206, 440, () => { skipped = true; Finish(true); });
        Refresh();
    }

    void Update()
    {
        if (done) return;
        Refresh();
        connectedFor = Connected ? connectedFor + Time.unscaledDeltaTime : 0f;
        if (connectedFor > 0.9f) Finish(true);      // ให้เห็น "เชื่อมต่อแล้ว" ครู่หนึ่ง
    }

    void Refresh()
    {
        hint.text = Hint();
        PaintStatus(pill, status);
    }

    public static void PaintStatus(Image pill, TMP_Text text)
    {
        text.text = StatusText;
        text.color = Connected ? BreezStyle.GreenDeep : BreezStyle.PinkInk;
        pill.color = Connected ? BreezStyle.GreenSoft : BreezStyle.PinkSoft;
    }

    void Finish(bool go)
    {
        if (done) return;
        done = true;
        open = null;
        if (go) proceed();
        ui.Close();
    }
}
