using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// กล่องข้อความบอกจังหวะหายใจแบบกล่อง 4-4-4-4 (สร้างเองตอนเล่น ไม่ต้องวางใน scene)
//   [ 4 ]  หายใจเข้า
//          สูดลมเข้าช้าๆ ทางจมูก
//   เข้า · กลั้น · ออก · กลั้น      <- ช่วงปัจจุบันเป็นสีเข้ม
// เด้งทุกครั้งที่เปลี่ยนช่วง และตัวเลขเด้งทุกวินาที
// =====================================================================
public class BoxBreathPrompt : MonoBehaviour
{
    static readonly Color Ink = new Color32(0x4A, 0x4A, 0x4A, 255);
    static readonly Color Muted = new Color32(0x8A, 0x8A, 0x8A, 255);
    static readonly Color CReady = new Color32(0xD9, 0xD9, 0xD9, 255);
    static readonly Color CIn = new Color32(0x9C, 0xCB, 0xEE, 255);     // ฟ้าอ่อน
    static readonly Color CHold = new Color32(0xF5, 0xD9, 0x8E, 255);   // เหลืองอ่อน
    static readonly Color COut = new Color32(0xB5, 0xD3, 0x8A, 255);    // เขียวอ่อน

    RectTransform panel, circle;
    Image circleImg;
    TextMeshProUGUI number, title, hint;
    TextMeshProUGUI[] chips;
    Image[] chipBg;
    FlowerSpawner.BoxPhase phase = FlowerSpawner.BoxPhase.Ready;
    float panelPop = 1f, numberPop = 1f;
    string baseHint = "";

    public static BoxBreathPrompt Create(TMP_FontAsset font)
    {
        var go = new GameObject("BoxBreathPrompt", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var p = go.AddComponent<BoxBreathPrompt>();
        p.Build(font);
        go.SetActive(false);
        return p;
    }

    void Build(TMP_FontAsset font)
    {
        var round = RoundedSprite();

        panel = Rect("Panel", transform, new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(640, 210));
        var bg = panel.gameObject.AddComponent<Image>();
        bg.sprite = round; bg.type = Image.Type.Sliced; bg.color = new Color(1f, 1f, 1f, 0.9f); bg.raycastTarget = false;

        circle = Rect("Count", panel, new Vector2(0.5f, 0.5f), new Vector2(-220, 14), new Vector2(140, 140));
        circleImg = circle.gameObject.AddComponent<Image>();
        circleImg.sprite = round; circleImg.type = Image.Type.Sliced; circleImg.color = CReady; circleImg.raycastTarget = false;
        number = Label("Number", circle, font, 84, Ink, Vector2.zero, new Vector2(140, 140), FontStyles.Bold);

        title = Label("Title", panel, font, 56, Ink, new Vector2(70, 46), new Vector2(400, 70), FontStyles.Bold);
        title.alignment = TextAlignmentOptions.Left;
        hint = Label("Hint", panel, font, 26, Muted, new Vector2(70, -6), new Vector2(400, 40), FontStyles.Normal);
        hint.alignment = TextAlignmentOptions.Left;

        string[] names = { "เข้า", "กลั้น", "ออก", "กลั้น" };
        chips = new TextMeshProUGUI[4];
        chipBg = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            var c = Rect("Step" + i, panel, new Vector2(0.5f, 0.5f), new Vector2(-30 + i * 92, -62), new Vector2(84, 36));
            chipBg[i] = c.gameObject.AddComponent<Image>();
            chipBg[i].sprite = round; chipBg[i].type = Image.Type.Sliced; chipBg[i].raycastTarget = false;
            chips[i] = Label("Text", c, font, 22, Ink, Vector2.zero, new Vector2(84, 36), FontStyles.Normal);
            chips[i].text = names[i];
        }
        SetPhase(FlowerSpawner.BoxPhase.Ready);
    }

    // ---------------- ใช้งาน ----------------
    public void Show() { gameObject.SetActive(true); panelPop = 0.85f; }
    public void Hide() { gameObject.SetActive(false); }

    public void SetPhase(FlowerSpawner.BoxPhase p)
    {
        phase = p;
        panelPop = 0.88f;
        Color c = CReady;
        int step = -1;
        switch (p)
        {
            case FlowerSpawner.BoxPhase.Ready: title.text = "เตรียมตัว"; baseHint = "ผึ้งจะพาไปตามแนวดอกไม้"; break;
            case FlowerSpawner.BoxPhase.Inhale: title.text = "หายใจเข้า"; baseHint = "สูดลมเข้าช้าๆ ทางจมูก"; c = CIn; step = 0; break;
            case FlowerSpawner.BoxPhase.HoldLow: title.text = "กลั้นหายใจ"; baseHint = "ค้างไว้ ผึ้งบินตรงไปเก็บดอกไม้"; c = CHold; step = 1; break;
            case FlowerSpawner.BoxPhase.Exhale: title.text = "หายใจออก"; baseHint = "เป่าลมออกยาวๆ ให้ผึ้งลอยขึ้น"; c = COut; step = 2; break;
            case FlowerSpawner.BoxPhase.HoldHigh: title.text = "กลั้นหายใจ"; baseHint = "ค้างไว้ เก็บโคลเวอร์ด้านบน"; c = CHold; step = 3; break;
            case FlowerSpawner.BoxPhase.Done: title.text = "เยี่ยมมาก!"; baseHint = "หายใจครบทุกรอบแล้ว"; break;
        }
        circleImg.color = c;
        hint.text = baseHint;
        for (int i = 0; i < 4; i++)
        {
            bool on = i == step;
            chipBg[i].color = on ? c : new Color(0.93f, 0.93f, 0.93f, 1f);
            chips[i].color = on ? Ink : Muted;
            chips[i].fontStyle = on ? FontStyles.Bold : FontStyles.Normal;
        }
    }

    public void SetCount(int n)
    {
        number.text = n > 0 ? n.ToString() : "";
        numberPop = 1.35f;
    }

    /// <summary>เตือนเบาๆ เมื่อทำไม่ตรงจังหวะ</summary>
    public void SetNudge(FlowerSpawner.BoxPhase p, bool blowing, float elapsed)
    {
        string h = baseHint;
        if (p == FlowerSpawner.BoxPhase.Inhale && blowing) h = "ยังไม่ต้องเป่านะ สูดลมเข้าก่อน";
        else if ((p == FlowerSpawner.BoxPhase.HoldLow || p == FlowerSpawner.BoxPhase.HoldHigh) && blowing) h = "กลั้นไว้ก่อนนะ ยังไม่ต้องเป่า";
        else if (p == FlowerSpawner.BoxPhase.Exhale && !blowing && elapsed > 0.8f) h = "เป่าลมออกต่อเนื่องอีกนิด";
        if (hint.text != h) hint.text = h;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        panelPop = Mathf.MoveTowards(panelPop, 1f, dt * 1.2f);
        numberPop = Mathf.MoveTowards(numberPop, 1f, dt * 2.2f);
        panel.localScale = Vector3.one * EaseBack(panelPop);
        number.rectTransform.localScale = Vector3.one * numberPop;
        // วงกลมหายใจ: ขยายตอนหายใจเข้า หดตอนหายใจออก
        float s = 1f;
        if (phase == FlowerSpawner.BoxPhase.Inhale) s = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 1.6f);
        circle.localScale = Vector3.one * s;
    }

    static float EaseBack(float v) => v >= 1f ? 1f : 1f + (v - 1f) * (1f - 2.2f * (1f - v));

    // ---------------- สร้าง UI ----------------
    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, anchor.y >= 1f ? 1f : 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static TextMeshProUGUI Label(string name, Transform parent, TMP_FontAsset font, float size, Color color, Vector2 pos, Vector2 box, FontStyles style)
    {
        var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), pos, box);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = false;
        t.raycastTarget = false;
        return t;
    }

    // สี่เหลี่ยมมุมมนสุด (9-slice) สร้างตอนเล่น
    static Sprite RoundedSprite()
    {
        const int S = 128, R = 63;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, R, S - R), cy = Mathf.Clamp(y + 0.5f, R, S - R);
                float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                byte a = (byte)(Mathf.Clamp01(R - d + 0.5f) * 255);
                px[y * S + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(R, R, R, R));
    }
}
