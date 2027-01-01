using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// มาตรฐานหน้าตาของเกม (แก้ที่นี่ที่เดียว มีผลทุกหน้า)
// หน่วยเป็นพิกเซลบนเฟรม 1920x1080  —  บน iPhone แนวนอน 30 ≈ 11 pt (เล็กสุดที่อ่านสบาย)
// =====================================================================
public static class BreezStyle
{
    // ---------------- ขนาดฟอนต์ ----------------
    public const float Hero = 112f;      // ตัวเลขหลักหน้าสรุปผล / ตัวจับเวลาใหญ่
    public const float Title = 64f;      // หัวข้อหน้า / หัวข้อการ์ด
    public const float Stat = 56f;       // ตัวเลขสถิติ
    public const float Heading = 44f;    // หัวข้อย่อย / เวลาและคะแนนระหว่างเล่น
    public const float Body = 36f;       // ข้อความทั่วไป / ตัวหนังสือบนปุ่ม
    public const float Small = 30f;      // คำอธิบายประกอบ (เล็กสุดที่ใช้)

    // ---------------- ปุ่ม ----------------
    public const float ButtonHeight = 108f;
    public const float MinTouch = 120f;  // พื้นที่แตะขั้นต่ำ ≈ 44 pt ตามคำแนะนำของ Apple

    // ---------------- สี ----------------
    public static readonly Color Ink = new Color32(0x4A, 0x4A, 0x4A, 255);
    public static readonly Color Muted = new Color32(0x77, 0x77, 0x77, 255);
    public static readonly Color Green = new Color32(0x64, 0x94, 0x40, 255);        // ปุ่มหลัก (ตัวหนังสือขาวอ่านชัด 3.5:1)
    public static readonly Color GreenDeep = new Color32(0x4F, 0x7A, 0x32, 255);
    public static readonly Color GreenSoft = new Color32(0xEA, 0xF3, 0xDF, 255);    // ปุ่มรอง
    public static readonly Color PinkSoft = new Color32(0xFC, 0xE3, 0xE8, 255);
    public static readonly Color PinkInk = new Color32(0xB0, 0x52, 0x6E, 255);
    public static readonly Color YellowSoft = new Color32(0xFD, 0xF4, 0xD6, 255);
    public static readonly Color Dim = new Color(0.24f, 0.29f, 0.27f, 0.5f);        // ฉากหลังตอนมีการ์ดเปิด
    public static readonly Color Tile = new Color32(0xF7, 0xF8, 0xF3, 255);

    /// <summary>ขนาดเดิมในฉาก => ระดับมาตรฐานที่ใกล้ที่สุด</summary>
    public static float Snap(float size, string text)
    {
        bool number = StartsWithDigit(text);
        if (size >= 140f) return size;                       // ตัวเลขนับจังหวะหายใจ
        if (size >= 88f) return number ? Hero : Title;
        if (size >= 50f) return number ? Stat : Title;
        if (size >= 40f) return Heading;
        if (size > 30.5f) return Body;
        return Small;
    }

    static bool StartsWithDigit(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        s = s.TrimStart('\u200b', ' ');
        return s.Length > 0 && char.IsDigit(s[0]);
    }

    // ---------------- ภาพที่สร้างตอนเล่น ----------------
    static Sprite rounded, gradient;

    /// <summary>สี่เหลี่ยมมุมมน 9-slice (สูงไม่เกิน 128 = ทรงแคปซูล)</summary>
    public static Sprite Rounded
    {
        get
        {
            if (rounded != null) return rounded;
            const int S = 128; const float R = 64f;
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float dx = x + 0.5f - R, dy = y + 0.5f - R;
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(R - Mathf.Sqrt(dx * dx + dy * dy)) * 255f));
                }
            return rounded = Make(px, S, 63f);
        }
    }

    /// <summary>พื้นหลังไล่สีแบบเดียวกับหน้า Login (ชมพู → ครีม → เขียวอ่อน)</summary>
    public static Sprite Gradient
    {
        get
        {
            if (gradient != null) return gradient;
            const int S = 128;
            Color a = new Color32(0xFD, 0xE7, 0xEC, 255), m = new Color32(0xFF, 0xFA, 0xEE, 255), b = new Color32(0xEC, 0xF4, 0xDC, 255);
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float t = Mathf.Clamp01((x / (float)S + 1f - y / (float)S) * 0.5f);
                    px[y * S + x] = t < 0.5f ? Color.Lerp(a, m, t * 2f) : Color.Lerp(m, b, t * 2f - 1f);
                }
            return gradient = Make(px, S, 0f);
        }
    }

    static Sprite Make(Color32[] px, int size, float border)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        tex.SetPixels32(px);
        tex.Apply();
        var s = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
        s.hideFlags = HideFlags.HideAndDontSave;
        return s;
    }

    // ---------------- สร้าง UI ----------------
    /// <summary>x, y = กึ่งกลางของชิ้น วัดจากกึ่งกลางของ parent</summary>
    public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    /// <summary>กล่องมุมมน (radius = รัศมีมุม)</summary>
    public static Image Box(Transform parent, string name, Color color, float x, float y, float w, float h, float radius = 64f, bool shadow = false)
    {
        var img = Rect(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        img.sprite = Rounded;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 64f / Mathf.Max(1f, radius);
        img.color = color;
        img.raycastTarget = false;
        if (shadow)
        {
            var sh = img.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.35f, 0.4f, 0.3f, 0.08f);
            sh.effectDistance = new Vector2(0f, -8f);
        }
        return img;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color,
                                       float x, float y, float w, float h, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var t = Rect(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.raycastTarget = false;
        t.text = text;
        t.gameObject.AddComponent<ThaiText>();
        return t;
    }

    public static Button Button(Transform parent, string name, string label, TMP_FontAsset bold, Color bg, Color ink, float x, float y, float w, float h)
    {
        var img = Box(parent, name, bg, x, y, w, h);
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        Text(img.transform, "Label", label, bold, Body, ink, 0f, 0f, w - 32f, h);
        return b;
    }

    static TMP_FontAsset lastRegular, lastBold;

    /// <summary>ฟอนต์ของเกม (หาจากข้อความที่มีอยู่ในฉาก)</summary>
    public static void FindFonts(GameObject root, out TMP_FontAsset regular, out TMP_FontAsset bold)
    {
        regular = bold = null;
        if (root != null) foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (t.font == null) continue;
            if (t.font.name.Contains("Bold")) { if (bold == null) bold = t.font; }
            else if (regular == null) regular = t.font;
        }
        // จำไว้ใช้กับหน้าที่สร้างตอนเล่น / ฉากที่ไม่มีครบทั้งสองแบบ
        if (regular != null) lastRegular = regular; else regular = lastRegular;
        if (bold != null) lastBold = bold; else bold = lastBold;
        if (regular == null) regular = bold;
        if (bold == null) bold = regular;
    }
}
