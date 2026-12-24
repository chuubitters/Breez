using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// เครื่องมือสร้าง UI ร่วมกันของเมนูจัดหน้า (สี / ภาพ / ข้อความ / ตำแหน่ง)
public static class BreezUIKit
{
    // ---------------- สีของเกม (พาสเทล เขียวอ่อน ชมพูอ่อน เหลืองอ่อน) ----------------
    public static readonly Color Ink = new Color32(0x4A, 0x4A, 0x4A, 255);
    public static readonly Color Grey = new Color32(0x8C, 0x8C, 0x8C, 255);
    public static readonly Color Green = new Color32(0x8D, 0xB8, 0x66, 255);      // ปุ่มหลัก
    public static readonly Color GreenDeep = new Color32(0x5E, 0x8A, 0x3E, 255);  // ตัวเลขสำคัญ
    public static readonly Color GreenSoft = new Color32(0xEE, 0xF4, 0xE6, 255);  // ปุ่มรอง / พื้นตัวเลขหลัก
    public static readonly Color PinkSoft = new Color32(0xFC, 0xE3, 0xE8, 255);
    public static readonly Color PinkInk = new Color32(0xC2, 0x6A, 0x84, 255);
    public static readonly Color Tile = new Color32(0xF7, 0xF8, 0xF3, 255);
    public static readonly Color Field = new Color32(0xF3, 0xF6, 0xEF, 255);

    public static Sprite Pill => BreezStatusElementsBuilder.MakeSprite("ui_pill", BreezSpriteArt.RoundedRect(128, 63), 128, 63);
    public static Sprite Card => BreezStatusElementsBuilder.MakeSprite("ui_card", BreezSpriteArt.RoundedRect(128, 40), 128, 40);
    public static Sprite Flower => BreezStatusElementsBuilder.MakeSprite("ui_flower", BreezSpriteArt.Flower(128), 128, 0);

    public static TMP_FontAsset Regular => BreezThaiFontInstaller.EnsureFonts();
    public static TMP_FontAsset Bold => BreezThaiFontInstaller.BoldFont != null ? BreezThaiFontInstaller.BoldFont : BreezThaiFontInstaller.EnsureFonts();

    public static Sprite Logo
    {
        get
        {
            const string path = "Assets/element/UI/breez_logo.png";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.mipmapEnabled))
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }

    public static RectTransform Rect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(go, "Breez UI");
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    /// <summary>วางแบบยึดขอบบนของพ่อ: y = ระยะจากขอบบนถึงกึ่งกลาง (ค่าบวก = ลงล่าง)</summary>
    public static void PlaceTop(RectTransform rt, float x, float yFromTop, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, -yFromTop);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    public static void PlaceCenter(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool sliced = true)
    {
        var rt = Rect(parent, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.type = sliced && sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color)
    {
        var rt = Rect(parent, name);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        Style(t, font, size, color);
        t.text = text;
        return t;
    }

    public static void Style(TMP_Text t, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        Undo.RecordObject(t, "Breez UI");
        if (font != null) t.font = font;
        t.fontSize = size;
        t.enableAutoSizing = false;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.richText = true;
        t.raycastTarget = false;
        t.fontStyle = FontStyles.Normal;
        t.gameObject.SetActive(true);
    }

    /// <summary>เงานุ่มๆ ใต้การ์ด/ปุ่ม (ไม่ใช่เส้นขอบ)</summary>
    public static void SoftShadow(GameObject go, float alpha = 0.08f, float dist = 6f)
    {
        var s = go.GetComponent<Shadow>();
        if (s == null) s = Undo.AddComponent<Shadow>(go);
        s.effectColor = new Color(0f, 0f, 0f, alpha);
        s.effectDistance = new Vector2(0f, -dist);
    }

    public static void RemoveOutlines(GameObject go)
    {
        foreach (var o in go.GetComponentsInChildren<Outline>(true)) Undo.DestroyObjectImmediate(o);
    }

    /// <summary>ปุ่มทรงแคปซูล: primary = เขียวเต็ม ตัวอักษรขาว, secondary = เขียวอ่อน ตัวอักษรเขียวเข้ม</summary>
    public static void StyleButton(Button b, string label, bool primary, float w, float h, float fontSize = 32)
    {
        var img = b.GetComponent<Image>();
        if (img == null) img = Undo.AddComponent<Image>(b.gameObject);
        Undo.RecordObject(img, "Breez UI");
        img.sprite = Pill; img.type = Image.Type.Sliced; img.preserveAspect = false;
        img.color = primary ? Green : GreenSoft;
        img.raycastTarget = true;
        Undo.RecordObject(b, "Breez UI");
        b.targetGraphic = img;
        b.transition = Selectable.Transition.ColorTint;
        var cb = b.colors;
        cb.normalColor = Color.white; cb.highlightedColor = new Color(0.95f, 0.95f, 0.95f); cb.pressedColor = new Color(0.86f, 0.86f, 0.86f);
        cb.selectedColor = Color.white; b.colors = cb;
        RemoveOutlines(b.gameObject);
        if (primary) SoftShadow(b.gameObject, 0.12f, 5f);
        else { var s = b.GetComponent<Shadow>(); if (s != null) Undo.DestroyObjectImmediate(s); }

        // ป้ายชื่อปุ่ม: ใช้ TMP ตัวแรก ซ่อนตัวอื่น/รูปไอคอนเก่า
        TMP_Text text = null;
        foreach (var t in b.GetComponentsInChildren<TMP_Text>(true)) { if (text == null) text = t; else t.gameObject.SetActive(false); }
        foreach (var i in b.GetComponentsInChildren<Image>(true)) if (i != img) i.gameObject.SetActive(false);
        if (text == null) text = Text(b.transform, "Label", label, Bold, fontSize, Color.white);
        Stretch((RectTransform)text.transform);
        Style(text, Bold, fontSize, primary ? Color.white : GreenDeep);
        text.text = label;
        ((RectTransform)b.transform).sizeDelta = new Vector2(w, h);
    }
}
