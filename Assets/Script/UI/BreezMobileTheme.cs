using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// จัดทุกหน้าให้ใช้ขนาดฟอนต์ / ปุ่ม / สีปุ่มตาม BreezStyle (ทำงานเองตอนเปิดฉาก)
// BreezScreenFit เรียกหลังจัดเฟรมแล้ว — หน้า Mood Tracking จัดเองใน MoodTrackingView
// =====================================================================
public static class BreezMobileTheme
{
    static TMP_FontAsset bold;

    public static void Apply(GameObject canvasRoot)
    {
        BreezStyle.FindFonts(canvasRoot, out _, out bold);
        foreach (var t in canvasRoot.GetComponentsInChildren<TMP_Text>(true))
            if (!Skip(t.transform))
                t.fontSize = t.GetComponentInParent<Button>(true) != null && t.fontSize < 60f ? BreezStyle.Body : BreezStyle.Snap(t.fontSize, t.text);

        foreach (var rt in canvasRoot.GetComponentsInChildren<RectTransform>(true))
            if (!Skip(rt)) Layout(rt);

        foreach (var b in canvasRoot.GetComponentsInChildren<Button>(true)) TouchArea(b);
    }

    static bool Skip(Transform t) =>
        t.GetComponentInParent<DailyHistoryPanel>(true) != null || t.GetComponentInParent<MoodTrackingView>(true) != null;

    // ---------------- จัดตามชื่อชิ้นส่วน ----------------
    static void Layout(RectTransform rt)
    {
        switch (rt.name)
        {
            case "HowToPlayPanel":
                var dim = rt.GetComponent<Image>();      // พื้นหลังเข้มขึ้น => เห็นขอบการ์ดชัด (เดิมกลืนกับเมฆขาว)
                if (dim != null) dim.color = BreezStyle.Dim;
                Place(rt, "Card/StartButton", 0, -288, 340, BreezStyle.ButtonHeight);
                Size(rt, "Card/StartButton/Label", 340, BreezStyle.ButtonHeight);
                Primary(rt, "Card/StartButton");
                break;

            case "BreezResultCard": ResultCard(rt); break;

            case "SelectPanel":      // Calm Flow: เลือกเวลา
                Set(rt, rt.anchoredPosition.x, 96, 1080, 660);
                Place(rt, "Title", 0, 258, 900, 80);
                Place(rt, "Subtitle", 0, 194, 900, 44);
                for (int i = 1; i <= 3; i++) Place(rt, "Duration" + i, (i - 2) * 310, 92, 284, BreezStyle.ButtonHeight);
                Place(rt, "Ready", 0, -6, 700, 44);
                Place(rt, "ReadyTimer", 0, -96, 600, 130);
                Place(rt, "StartButton", 0, -246, 380, BreezStyle.ButtonHeight);
                Primary(rt, "StartButton");
                break;

            case "PausePanel":
                Place(rt, "Card", 0, 0, 800, 480);
                Place(rt, "Card/Title", 0, 140, 720, 80);
                Place(rt, "Card/Body", 0, 52, 720, 44);
                Place(rt, "Card/ResumeButton", -178, -112, 330, BreezStyle.ButtonHeight);
                Place(rt, "Card/EndButton", 178, -112, 330, BreezStyle.ButtonHeight);
                Primary(rt, "Card/ResumeButton");
                Secondary(rt, "Card/EndButton");
                break;

            case "HUD":
                Place(rt, "PauseButton", 744, 424, 230, 96);
                Place(rt, "CountPill", 744, 312, 270, 88);
                Size(rt, "CountPill/Count", 270, 88);
                break;

            case "SettingCard":
                Place(rt, "Title", -640, 338, 900, 80);
                Place(rt, "ResetButton", 306, -282, 236, 104); Size(rt, "ResetButton/Label", 236, 104);
                Place(rt, "SaveButton", 558, -282, 236, 104); Size(rt, "SaveButton/Label", 236, 104);
                Primary(rt, "SaveButton");
                Secondary(rt, "ResetButton");
                break;

            case "LoginCard": LoginCard(rt); break;

            case "Time":             // Breathe & Focus: เวลา (บนกลาง) + คะแนน (บนขวา) ในป้ายขาวเหมือน Power Release
                if (rt.parent.Find("Score") != null && rt.parent.GetComponent<Canvas>() != null)
                {
                    HudPill(rt, 0, 454, 250);
                    HudPill((RectTransform)rt.parent.Find("Score"), 700, 436, 360);
                }
                break;

            case "start bt": rt.sizeDelta = new Vector2(370, 125); break;      // ปุ่ม "เริ่มเลย" หน้า Home
        }

        // ปุ่ม "จบการฝึก" (Soundscape): ตัวหนังสือเข้มให้อ่านง่าย
        var end = rt.GetComponent<Image>();
        if (end != null && end.sprite != null && end.sprite.name.StartsWith("end") && rt.GetComponent<Button>() != null)
            foreach (var t in rt.GetComponentsInChildren<TMP_Text>(true)) { t.color = BreezStyle.GreenDeep; if (bold != null) t.font = bold; }

        if (rt.GetComponent<BreathStatusUI>() != null) FontOf(rt, "Label", BreezStyle.Body);
        if (rt.GetComponent<GadgetStatusUI>() != null)
        {
            rt.sizeDelta = new Vector2(560, 100);
            var l = Find<TMP_Text>(rt, "Label");
            if (l != null) { l.fontSize = BreezStyle.Small; l.enableWordWrapping = false; l.overflowMode = TextOverflowModes.Ellipsis; }
            FontOf(rt, "Battery", BreezStyle.Small);
        }

        // ชื่อหน้า (ลูกชั้นแรกของ Canvas) = ตัวหนา สีเดียวกันทุกหน้า
        var title = rt.GetComponent<TMP_Text>();
        if (title != null && title.fontSize == BreezStyle.Title && rt.parent.GetComponent<Canvas>() != null)
        {
            title.color = BreezStyle.Ink;
            if (bold != null) title.font = bold;
        }

        // ปุ่มกลับ: ใหญ่ขึ้น ตำแหน่งเดียวกันทุกหน้า (ขอบซ้ายเดิม)
        var img = rt.GetComponent<Image>();
        if (img != null && img.sprite != null && img.sprite.name.StartsWith("back-bt") && rt.GetComponent<Button>() != null)
        {
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(300, 95);
            rt.anchoredPosition = new Vector2(242f - BreezScreenFit.Design.x * 0.5f, BreezScreenFit.Design.y * 0.5f - 104f);
        }
    }

    static void HudPill(RectTransform text, float x, float y, float w)
    {
        Set(text, x, y, w, 88);
        var t = text.GetComponent<TMP_Text>();
        if (t != null) { t.alignment = TextAlignmentOptions.Center; t.color = BreezStyle.Ink; t.enableWordWrapping = false; }
        var pill = BreezStyle.Box(text.parent, text.name + "Pill", new Color(1f, 1f, 1f, 0.92f), x, y, w, 88);
        pill.transform.SetSiblingIndex(text.GetSiblingIndex());
    }

    static void ResultCard(RectTransform card)
    {
        const float grow = 26f;
        card.sizeDelta += new Vector2(40f, grow);
        foreach (var n in new[] { "ReplayButton", "HomeButton" })
        {
            var b = card.Find(n) as RectTransform;
            if (b == null) continue;
            b.sizeDelta = new Vector2(384f, BreezStyle.ButtonHeight);
            b.anchoredPosition = new Vector2(n == "HomeButton" ? 204f : -204f, b.anchoredPosition.y - 12f);
        }
        Primary(card, "ReplayButton");
        Secondary(card, "HomeButton");

        foreach (Transform tile in card)
            if (tile.name.StartsWith("Stat"))
                foreach (var t in tile.GetComponentsInChildren<TMP_Text>(true))
                    if (t.name != "Label") t.fontSize = BreezStyle.Stat;

        // แถวดอกไม้ (Breathe & Focus) ถูกย่อไว้ => ชดเชยให้ตัวอักษรเท่ามาตรฐาน
        var row = card.Find("FlowerRow");
        if (row == null) return;
        float k = Mathf.Max(0.1f, row.localScale.x);
        string[] ids = { "pink", "yellow", "clover" };
        int[] points = { 10, 20, 50 };
        for (int i = 0; i < ids.Length; i++)
        {
            FontOf(row, "Count_" + ids[i], BreezStyle.Heading / k);
            FontOf(row, "Points_" + ids[i], BreezStyle.Small / k);
            var p = Find<TMP_Text>(row, "Points_" + ids[i]);
            if (p != null) { p.text = "ดอกละ " + points[i]; p.rectTransform.anchoredPosition += new Vector2(0f, -4f); }
        }
    }

    static void LoginCard(RectTransform card)
    {
        card.sizeDelta = new Vector2(840f, card.sizeDelta.y);
        var lg = card.GetComponent<VerticalLayoutGroup>();
        if (lg != null) { lg.padding = new RectOffset(72, 72, 30, 32); lg.spacing = 8f; }
        foreach (var le in card.GetComponentsInChildren<LayoutElement>(true))
        {
            switch (le.name)
            {
                case "Logo": le.preferredHeight = 76f; break;
                case "Title": le.preferredHeight = 62f; break;
                case "Subtitle": le.preferredHeight = 42f; break;
                case "Spacer": le.preferredHeight = 4f; break;
                case "NameLabel": case "EmailLabel": case "PasswordLabel": le.preferredHeight = 42f; break;
                case "NameInput": case "EmailInput": case "PasswordInput": le.preferredHeight = 84f; break;
                case "Status": le.preferredHeight = 40f; break;
                case "SubmitButton": le.preferredHeight = 104f; break;
                case "SwitchModeButton": le.preferredHeight = 84f; break;
            }
        }
        FontOf(card, "Title", BreezStyle.Heading);
        foreach (var f in card.GetComponentsInChildren<TMP_InputField>(true))
        {
            if (f.textComponent != null) f.textComponent.fontSize = BreezStyle.Body;
            if (f.placeholder is TMP_Text ph) ph.fontSize = BreezStyle.Body;
            f.pointSize = BreezStyle.Body;
        }
        Primary(card, "SubmitButton");
        var sw = card.Find("SwitchModeButton");
        if (sw != null) foreach (var t in sw.GetComponentsInChildren<TMP_Text>(true)) { t.fontSize = BreezStyle.Small; t.color = BreezStyle.PinkInk; }
    }

    // ---------------- ปุ่ม ----------------
    static void Primary(Transform root, string path) => Paint(root, path, BreezStyle.Green, Color.white, true);
    static void Secondary(Transform root, string path) => Paint(root, path, BreezStyle.GreenSoft, BreezStyle.GreenDeep, false);

    static void Paint(Transform root, string path, Color bg, Color ink, bool primary)
    {
        var b = Find<Button>(root, path);
        if (b == null) return;
        var img = b.GetComponent<Image>();
        if (img != null) img.color = bg;
        foreach (var t in b.GetComponentsInChildren<TMP_Text>(true)) { t.color = ink; t.fontSize = BreezStyle.Body; if (bold != null) t.font = bold; }
        if (!primary) return;
        var fx = b.GetComponent<BreezButtonFx>();
        if (fx == null) fx = b.gameObject.AddComponent<BreezButtonFx>();
        fx.breathe = true;
    }

    /// <summary>ขยายพื้นที่แตะของปุ่มเล็กโดยหน้าตาไม่เปลี่ยน</summary>
    static void TouchArea(Button b)
    {
        var g = b.targetGraphic;
        if (g == null) g = b.GetComponent<Graphic>();
        if (g == null || g.transform != b.transform) return;
        var s = ((RectTransform)b.transform).rect.size;
        if (s.x < 1f || s.y < 1f) return;
        float y = Mathf.Max(0f, (BreezStyle.MinTouch - s.y) * 0.5f);
        float x = Mathf.Clamp((BreezStyle.MinTouch - s.x) * 0.5f, 0f, 5f);     // แถวไอคอน/สีอยู่ชิดกัน
        g.raycastPadding = new Vector4(-x, -y, -x, -y);
    }

    // ---------------- ตัวช่วย ----------------
    static T Find<T>(Transform root, string path) where T : Component
    {
        var t = root.Find(path);
        return t != null ? t.GetComponent<T>() : null;
    }

    static void FontOf(Transform root, string path, float size)
    {
        var t = Find<TMP_Text>(root, path);
        if (t != null) t.fontSize = size;
    }

    static void Place(Transform root, string path, float x, float y, float w, float h)
    {
        var rt = root.Find(path) as RectTransform;
        if (rt != null) Set(rt, x, y, w, h);
    }

    static void Size(Transform root, string path, float w, float h)
    {
        var rt = root.Find(path) as RectTransform;
        if (rt != null && rt.anchorMin == rt.anchorMax) rt.sizeDelta = new Vector2(w, h);
    }

    static void Set(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }
}
