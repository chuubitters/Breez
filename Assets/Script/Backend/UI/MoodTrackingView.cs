using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// หน้าตา Mood Tracking (สไตล์เดียวกับหน้า Login) สร้างตอนเปิดฉาก แล้วต่อเข้าช่องของ MoodTrackingScreen
//   ซ้ายบน  : วันนี้คุณรู้สึกอย่างไร? => แตะหน้าอารมณ์ 1 ครั้ง = บันทึกเลย (งานหลักของหน้านี้)
//   ซ้ายล่าง : สรุป 7 วัน (เล่นกี่ครั้ง / ต่อเนื่องกี่วัน / อารมณ์ที่พบบ่อย + แยกตามเกม)
//   ขวา     : เล่นล่าสุด 3 รายการ + ปุ่มดูประวัติ
// ของเดิมในฉากถูกซ่อน ไม่ได้ลบ
// =====================================================================
public class MoodTrackingView : MonoBehaviour
{
    TMP_FontAsset regular, bold;

    public static void Build(MoodTrackingScreen s)
    {
        if (s.GetComponentInChildren<MoodTrackingView>(true) != null) return;
        var root = BreezStyle.Rect(s.transform, "MoodView", 0, 0, 0, 0);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        var v = root.gameObject.AddComponent<MoodTrackingView>();
        BreezStyle.FindFonts(s.gameObject, out v.regular, out v.bold);

        var flower = FlowerSprite(s.transform);
        foreach (Transform c in s.transform)
        {
            if (c == root || c.name == "Background" || c.name == "DailyHistory" || (s.backButton != null && c == s.backButton.transform)) continue;
            c.gameObject.SetActive(false);
        }
        var bg = s.transform.Find("Background");
        root.SetSiblingIndex(bg != null ? bg.GetSiblingIndex() + 1 : 0);
        if (bg != null && bg.GetComponent<Image>() != null)
        {
            bg.GetComponent<Image>().sprite = BreezStyle.Gradient;
            bg.GetComponent<Image>().color = Color.white;
        }
        v.Flowers(flower);
        v.Header(s);
        v.MoodCard(s);
        v.WeekCard(s);
        v.RecentCard(s);
    }

    static Sprite FlowerSprite(Transform root)
    {
        foreach (var i in root.GetComponentsInChildren<Image>(true))
            if (i.name.StartsWith("Flower") && i.sprite != null) return i.sprite;
        return null;
    }

    // ---------------- พื้นหลัง ----------------
    void Flowers(Sprite sp)
    {
        if (sp == null) return;
        Color pink = new Color32(0xF8, 0xC9, 0xD4, 140), green = new Color32(0xD9, 0xE8, 0xB0, 160), yellow = new Color32(0xF6, 0xE3, 0x9C, 150);
        Flower(sp, pink, -900, -300, 260, 0.1f);
        Flower(sp, yellow, -930, 110, 130, 0.2f);
        Flower(sp, green, 905, 400, 210, 0.15f);
        Flower(sp, pink, 920, -60, 150, 0.25f);
        Flower(sp, yellow, 890, -440, 220, 0.3f);
        Flower(sp, green, 420, 480, 120, 0.35f);
    }

    void Flower(Sprite sp, Color c, float x, float y, float size, float delay)
    {
        var img = BreezStyle.Rect(transform, "Flower", x, y, size, size).gameObject.AddComponent<Image>();
        img.sprite = sp;
        img.color = c;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.gameObject.AddComponent<FlowerResultIcon>().delay = delay;
    }

    // ---------------- หัวข้อ ----------------
    void Header(MoodTrackingScreen s)
    {
        BreezStyle.Text(transform, "Title", "บันทึกอารมณ์", bold, BreezStyle.Title, BreezStyle.Ink, 0, 452, 800, 84);
        s.dateText = BreezStyle.Text(transform, "Date", "", regular, BreezStyle.Small, BreezStyle.Muted, 0, 394, 800, 42);
    }

    // ---------------- การ์ดเลือกอารมณ์ ----------------
    void MoodCard(MoodTrackingScreen s)
    {
        const float W = 1010, H = 440;
        var card = Card("MoodCard", -355, 136, W, H);
        Left(card, "Question", "วันนี้คุณรู้สึกอย่างไร?", bold, BreezStyle.Heading, BreezStyle.Ink, 44, 62, 560, 60, W, H);
        var history = BreezStyle.Button(card, "MoodHistory", "ประวัติอารมณ์", bold, BreezStyle.PinkSoft, BreezStyle.PinkInk, W / 2 - 176, H / 2 - 62, 284, 84);

        int n = s.moodButtons != null ? s.moodButtons.Length : 0;
        float step = 188, x0 = -(n - 1) * step / 2f;
        for (int i = 0; i < n; i++)
        {
            var mb = s.moodButtons[i];
            var sprite = mb.icon != null ? mb.icon.sprite : null;
            var tile = BreezStyle.Box(card, "Mood " + mb.mood, BreezStyle.Tile, x0 + i * step, -14, 176, 206, 40);
            tile.raycastTarget = true;
            var b = tile.gameObject.AddComponent<Button>();
            b.targetGraphic = tile;
            var colors = b.colors;                                   // ตอนรอ 5 นาที: จางลงพออ่านออก
            colors.disabledColor = new Color(1f, 1f, 1f, 0.6f);
            b.colors = colors;
            var icon = BreezStyle.Rect(tile.transform, "Icon", 0, 26, 118, 118).gameObject.AddComponent<Image>();
            icon.sprite = sprite;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            BreezStyle.Text(tile.transform, "Label", BreezText.Mood(mb.mood), bold, BreezStyle.Small, BreezStyle.Ink, 0, -72, 172, 44);
            mb.button = b;
            mb.frame = tile;
            mb.icon = icon;
        }

        var pill = BreezStyle.Box(card, "StatusPill", BreezStyle.GreenSoft, 0, -H / 2 + 56, W - 72, 68);
        s.statusText = BreezStyle.Text(pill.transform, "Status", "", regular, BreezStyle.Small, BreezStyle.GreenDeep, 0, 0, W - 120, 56);
        s.frameNormal = BreezStyle.Tile;
        s.thaiMoodNames = true;
        moodHistory = history;
    }

    Button moodHistory;

    // ---------------- สรุป 7 วัน ----------------
    void WeekCard(MoodTrackingScreen s)
    {
        const float W = 1010, H = 368;
        var card = Card("WeekCard", -355, -292, W, H);
        Left(card, "Heading", "สรุป 7 วันที่ผ่านมา", bold, BreezStyle.Heading, BreezStyle.Ink, 44, 52, 700, 60, W, H);

        const float tw = 298, th = 148, ty = 18;
        var a = BreezStyle.Box(card, "Sessions", BreezStyle.GreenSoft, -312, ty, tw, th, 36);
        Label(a, "เล่นทั้งหมด");
        s.sessionsText = Value(a);
        var b = BreezStyle.Box(card, "Streak", BreezStyle.YellowSoft, 0, ty, tw, th, 36);
        Label(b, "เล่นต่อเนื่อง");
        s.streakText = Value(b);
        var c = BreezStyle.Box(card, "TopMood", BreezStyle.PinkSoft, 312, ty, tw, th, 36);
        Label(c, "อารมณ์ที่พบบ่อย");
        s.topMoodIcon = BreezStyle.Rect(c.transform, "Icon", -96, -26, 68, 68).gameObject.AddComponent<Image>();
        s.topMoodIcon.preserveAspect = true;
        s.topMoodIcon.raycastTarget = false;
        s.topMoodIcon.enabled = false;
        s.topMoodText = BreezStyle.Text(c.transform, "Value", "", bold, BreezStyle.Body, BreezStyle.Ink, 42, -26, 196, 56);

        s.calmCountText = Chip(card, "Calm", -322, 278);
        s.powerCountText = Chip(card, "Power", -17, 312);
        s.focusCountText = Chip(card, "Focus", 305, 312);
    }

    void Label(Image tile, string text) =>
        BreezStyle.Text(tile.transform, "Label", text, regular, BreezStyle.Small, BreezStyle.Muted, 0, 40, 280, 42);

    TMP_Text Value(Image tile) =>
        BreezStyle.Text(tile.transform, "Value", "–", bold, BreezStyle.Stat, BreezStyle.Ink, 0, -26, 280, 76);

    TMP_Text Chip(RectTransform card, string name, float x, float w)
    {
        var c = BreezStyle.Box(card, name + "Chip", BreezStyle.Tile, x, -122, w, 72);
        return BreezStyle.Text(c.transform, "Text", "", regular, BreezStyle.Small, BreezStyle.Ink, 0, 0, w - 30, 56);
    }

    // ---------------- เล่นล่าสุด ----------------
    void RecentCard(MoodTrackingScreen s)
    {
        const float W = 690, H = 832;
        var card = Card("RecentCard", 515, -60, W, H);
        Left(card, "Heading", "เล่นล่าสุด", bold, BreezStyle.Heading, BreezStyle.Ink, 44, 62, 500, 60, W, H);

        s.recentRows = new MoodTrackingScreen.RecentRow[3];
        for (int i = 0; i < 3; i++)
        {
            const float RW = 626, RH = 176;
            var row = BreezStyle.Box(card, "Row" + i, BreezStyle.Tile, 0, 214 - i * 190, RW, RH, 36);
            var rt = (RectTransform)row.transform;
            s.recentRows[i] = new MoodTrackingScreen.RecentRow
            {
                root = row.gameObject,
                title = Left(rt, "Title", "", bold, BreezStyle.Body, BreezStyle.Ink, 30, 42, 440, 50, RW, RH),
                detail = Left(rt, "Detail", "", regular, BreezStyle.Small, BreezStyle.Muted, 30, 112, 470, 88, RW, RH),
                score = BreezStyle.Text(rt, "Score", "", bold, BreezStyle.Heading, BreezStyle.GreenDeep, RW / 2 - 76, 0, 120, 60),
            };
            row.gameObject.SetActive(false);
        }
        s.emptyRecentText = BreezStyle.Text(card, "Empty", "ยังไม่มีการเล่นใน 7 วันนี้\nลองเริ่มฝึกหายใจสัก 1 นาที", regular, BreezStyle.Small, BreezStyle.Muted, 0, 30, 600, 120);
        s.emptyRecentText.gameObject.SetActive(false);

        var all = BreezStyle.Button(card, "PlayHistory", "ดูประวัติการเล่นทั้งหมด", bold, BreezStyle.Green, Color.white, 0, -H / 2 + 86, 626, BreezStyle.ButtonHeight);
        s.seeAllButtons = new[] { moodHistory, all };
        s.historyButton = null;
    }

    // ---------------- ตัวช่วย ----------------
    RectTransform Card(string name, float x, float y, float w, float h) =>
        (RectTransform)BreezStyle.Box(transform, name, new Color(1f, 1f, 1f, 0.96f), x, y, w, h, 48, true).transform;

    /// <summary>ข้อความชิดซ้าย: left = ระยะจากขอบซ้าย, top = ระยะจากขอบบนถึงกึ่งกลางบรรทัด</summary>
    static TMP_Text Left(RectTransform p, string name, string text, TMP_FontAsset f, float size, Color c, float left, float top, float w, float h, float pw, float ph) =>
        BreezStyle.Text(p, name, text, f, size, c, -pw / 2 + left + w / 2, ph / 2 - top, w, h, TextAlignmentOptions.MidlineLeft);
}
