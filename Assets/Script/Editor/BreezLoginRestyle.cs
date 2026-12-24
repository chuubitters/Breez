using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// Breez > จัดหน้า Login ใหม่   (กดซ้ำได้)
//   พื้นหลังไล่สีพาสเทล (ชมพูอ่อน → ครีม → เขียวอ่อน เข้ากับโลโก้) + ดอกไม้ตกแต่งโยกเบาๆ
//   การ์ดขาวมุมมน: โลโก้ใหม่ → หัวข้อ → คำอธิบาย → ช่องกรอก (ทรงแคปซูล) → ปุ่มเข้าสู่ระบบ (เขียว) → ปุ่มสลับสมัคร (ชมพูอ่อน)
//   ใช้ช่องกรอก/ปุ่มเดิมที่ LoginUI ต่อไว้ จึงทำงานเหมือนเดิมทุกอย่าง ไม่มีเส้นขอบ
// =====================================================================
public static class BreezLoginRestyle
{
    [MenuItem("Breez/จัดหน้า Login ใหม่")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string path = null;
        foreach (var s in EditorBuildSettings.scenes)
            if (string.Equals(Path.GetFileNameWithoutExtension(s.path), BreezConfig.LoginScene, System.StringComparison.OrdinalIgnoreCase)) path = s.path;
        if (path == null || !File.Exists(path)) { EditorUtility.DisplayDialog("Breez", "ไม่พบหน้า Login ใน Build Settings", "OK"); return; }

        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var ui = Object.FindObjectOfType<LoginUI>(true);
        if (ui == null || ui.submitButton == null) { EditorUtility.DisplayDialog("Breez", "ไม่พบ LoginUI ในหน้า Login", "OK"); return; }
        var canvas = ui.submitButton.GetComponentInParent<Canvas>().rootCanvas.transform;

        // ---------- พื้นหลัง ----------
        var bgT = canvas.Find("Background");
        Image bg = bgT != null ? bgT.GetComponent<Image>() : null;
        if (bg == null) { bg = BreezUIKit.Img(canvas, "Background", null, Color.white, false); bg.transform.SetAsFirstSibling(); }
        Undo.RecordObject(bg, "Login");
        bg.sprite = BreezStatusElementsBuilder.MakeSprite("ui_login_bg", GradientBg(256), 256, 0);
        bg.type = Image.Type.Simple; bg.color = Color.white; bg.preserveAspect = false;
        BreezUIKit.Stretch(bg.rectTransform);

        // การ์ดเดิม (มี VerticalLayoutGroup จากเมนู Create Login Scene)
        var card = ui.submitButton.transform.parent as RectTransform;

        // ของตกแต่งเดิมที่วางลอยๆ บน Canvas => ซ่อน (ใช้ดอกไม้ชุดใหม่แทน)
        foreach (Transform c in canvas)
        {
            if (c == bg.transform || c == card || c.name == "LoginDeco") continue;
            if (c.GetComponent<Image>() != null && c.GetComponentInChildren<Selectable>(true) == null) { Undo.RecordObject(c.gameObject, "Login"); c.gameObject.SetActive(false); }
        }

        // ---------- ดอกไม้ตกแต่ง ----------
        var oldDeco = canvas.Find("LoginDeco");
        if (oldDeco != null) Undo.DestroyObjectImmediate(oldDeco.gameObject);
        var deco = BreezUIKit.Rect(canvas, "LoginDeco");
        BreezUIKit.Stretch(deco);
        deco.SetSiblingIndex(bg.transform.GetSiblingIndex() + 1);
        var flower = BreezUIKit.Flower;
        (float x, float y, float s, Color32 c)[] flowers =
        {
            (-760f, 330f, 260f, new Color32(0xF8, 0xC9, 0xD4, 150)), (-610f, -360f, 180f, new Color32(0xD9, 0xE8, 0xB0, 160)),
            (720f, 360f, 200f, new Color32(0xF6, 0xE3, 0x9C, 150)), (800f, -250f, 280f, new Color32(0xF8, 0xC9, 0xD4, 130)),
            (-860f, -60f, 120f, new Color32(0xF6, 0xE3, 0x9C, 140)), (560f, -430f, 130f, new Color32(0xD9, 0xE8, 0xB0, 150)),
        };
        for (int i = 0; i < flowers.Length; i++)
        {
            var f = flowers[i];
            var img = BreezUIKit.Img(deco, "Flower" + i, flower, f.c, false);
            img.preserveAspect = true;
            BreezUIKit.PlaceCenter(img.rectTransform, f.x, f.y, f.s, f.s);
            img.gameObject.AddComponent<FlowerResultIcon>().delay = 0.1f + i * 0.08f;   // เด้งเข้า + โยกเบาๆ
        }

        // ---------- การ์ด ----------
        var cardImg = card.GetComponent<Image>();
        Undo.RecordObject(cardImg, "Login");
        cardImg.sprite = BreezUIKit.Card; cardImg.type = Image.Type.Sliced; cardImg.color = new Color(1f, 1f, 1f, 0.96f);
        BreezUIKit.RemoveOutlines(card.gameObject);
        BreezUIKit.SoftShadow(card.gameObject, 0.07f, 10f);
        var layout = card.GetComponent<VerticalLayoutGroup>();
        if (layout != null)
        {
            Undo.RecordObject(layout, "Login");
            layout.padding = new RectOffset(64, 64, 52, 48);
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.UpperCenter;
        }
        Undo.RecordObject(card, "Login");
        card.sizeDelta = new Vector2(660, card.sizeDelta.y);
        card.anchoredPosition = Vector2.zero;

        // โลโก้ (แทนข้อความ "breez")
        var brand = card.Find("Brand");
        if (brand != null) { Undo.RecordObject(brand.gameObject, "Login"); brand.gameObject.SetActive(false); }
        var logoT = card.Find("Logo");
        Image logo = logoT != null ? logoT.GetComponent<Image>() : BreezUIKit.Img(card, "Logo", null, Color.white, false);
        logo.sprite = BreezUIKit.Logo; logo.preserveAspect = true; logo.type = Image.Type.Simple;
        logo.transform.SetSiblingIndex(0);
        Pref(logo.gameObject, 96);

        // หัวข้อ / คำอธิบาย
        if (ui.titleText != null) { BreezUIKit.Style(ui.titleText, BreezUIKit.Bold, 40, BreezUIKit.Ink); Pref(ui.titleText.gameObject, 56); }
        var sub = card.Find("Subtitle");
        if (sub != null)
        {
            var st = sub.GetComponent<TMP_Text>();
            BreezUIKit.Style(st, BreezUIKit.Regular, 22, BreezUIKit.Grey);
            st.text = "เข้าสู่ระบบเพื่อบันทึกการฝึกหายใจของคุณ";
            Pref(sub.gameObject, 34);
        }

        // ป้ายชื่อช่องกรอก
        SetLabel(card, "NameLabel", "ชื่อที่แสดง");
        if (ui.nameGroup != null) SetLabel(ui.nameGroup.transform, "NameLabel", "ชื่อที่แสดง");
        SetLabel(card, "EmailLabel", "อีเมล");
        SetLabel(card, "PasswordLabel", "รหัสผ่าน");

        StyleInput(ui.nameInput, "เช่น พิม");
        StyleInput(ui.emailInput, "you@example.com");
        StyleInput(ui.passwordInput, "อย่างน้อย 6 ตัวอักษร");

        if (ui.statusText != null) { BreezUIKit.Style(ui.statusText, BreezUIKit.Regular, 20, BreezUIKit.GreenDeep); ui.statusText.enableWordWrapping = true; }

        // ปุ่มหลัก (เขียว) / ปุ่มสลับสมัคร (ชมพูอ่อน)
        BreezUIKit.StyleButton(ui.submitButton, "เข้าสู่ระบบ", true, 532, 76, 30);
        Pref(ui.submitButton.gameObject, 76);
        if (ui.submitLabel == null || !ui.submitLabel.gameObject.activeSelf) ui.submitLabel = ui.submitButton.GetComponentInChildren<TMP_Text>(true);
        if (ui.switchModeButton != null)
        {
            BreezUIKit.StyleButton(ui.switchModeButton, "ยังไม่มีบัญชี? สมัครสมาชิก", false, 532, 60, 24);
            var img = ui.switchModeButton.GetComponent<Image>();
            img.color = BreezUIKit.PinkSoft;
            var t = ui.switchModeButton.GetComponentInChildren<TMP_Text>(true);
            if (t != null) t.color = BreezUIKit.PinkInk;
            ui.switchModeLabel = t;
            Pref(ui.switchModeButton.gameObject, 60);
        }
        EditorUtility.SetDirty(ui);

        BreezThaiFontInstaller.Apply(canvas.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorUtility.DisplayDialog("Breez", "จัดหน้า Login ใหม่แล้ว\n\n• โลโก้ใหม่ + พื้นหลังไล่สีพาสเทล + ดอกไม้ตกแต่ง\n• ช่องกรอกและปุ่มทรงมน ไม่มีเส้นขอบ\n• ปุ่มเข้าสู่ระบบสีเขียว / ปุ่มสมัครสีชมพูอ่อน", "OK");
    }

    // ---------------------------------------------------------------
    static void Pref(GameObject go, float h)
    {
        var le = go.GetComponent<LayoutElement>();
        if (le == null) le = Undo.AddComponent<LayoutElement>(go);
        le.preferredHeight = h;
    }

    static void SetLabel(Transform parent, string name, string text)
    {
        var t = parent.Find(name);
        if (t == null) return;
        var tmp = t.GetComponent<TMP_Text>();
        if (tmp == null) return;
        BreezUIKit.Style(tmp, BreezUIKit.Bold, 22, BreezUIKit.Ink, TextAlignmentOptions.MidlineLeft);
        tmp.text = text;
        Pref(t.gameObject, 30);
    }

    static void StyleInput(TMP_InputField f, string placeholder)
    {
        if (f == null) return;
        var img = f.GetComponent<Image>();
        if (img != null)
        {
            Undo.RecordObject(img, "Login");
            img.sprite = BreezUIKit.Pill; img.type = Image.Type.Sliced; img.color = BreezUIKit.Field;
        }
        BreezUIKit.RemoveOutlines(f.gameObject);
        Undo.RecordObject(f, "Login");
        var cb = f.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(0.97f, 0.97f, 0.97f); cb.selectedColor = new Color(0.94f, 0.97f, 0.92f); f.colors = cb;
        if (f.textViewport != null) { f.textViewport.offsetMin = new Vector2(28, 6); f.textViewport.offsetMax = new Vector2(-28, -6); }
        if (f.textComponent != null) { f.textComponent.fontSize = 24; f.textComponent.color = BreezUIKit.Ink; }
        if (f.placeholder is TMP_Text ph) { ph.text = placeholder; ph.fontSize = 24; ph.color = new Color(0.55f, 0.55f, 0.55f, 0.7f); }
        Pref(f.gameObject, 64);
    }

    // ไล่สีแนวทแยง: ชมพูอ่อน (บนซ้าย) → ครีม (กลาง) → เขียวอ่อน (ล่างขวา)
    static float[] GradientBg(int size)
    {
        var px = new float[size * size * 4];
        Color a = new Color32(0xFD, 0xE7, 0xEC, 255), m = new Color32(0xFF, 0xFA, 0xEE, 255), b = new Color32(0xEC, 0xF4, 0xDC, 255);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float t = Mathf.Clamp01((x / (float)size + (1f - y / (float)size)) * 0.5f);
                Color c = t < 0.5f ? Color.Lerp(a, m, t * 2f) : Color.Lerp(m, b, (t - 0.5f) * 2f);
                int k = (y * size + x) * 4;
                px[k] = c.r; px[k + 1] = c.g; px[k + 2] = c.b; px[k + 3] = 1f;
            }
        return px;
    }
}
