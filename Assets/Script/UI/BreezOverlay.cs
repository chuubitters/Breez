using TMPro;
using UnityEngine;
using UnityEngine.UI;

// การ์ดลอยเหนือทุกอย่างในหน้า (พื้นหลังมืด + การ์ดขาวกลางจอ) ใช้กับหน้าแนะนำ / หน้าเตือน
public class BreezOverlay : MonoBehaviour
{
    public RectTransform Card { get; private set; }
    public TMP_FontAsset Regular, Bold;
    CanvasGroup group;
    float t;
    bool closing;

    public static BreezOverlay Create(string name, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 1000;
        BreezScreenFit.SetupScaler(go.AddComponent<CanvasScaler>());
        go.AddComponent<GraphicRaycaster>();
        var o = go.AddComponent<BreezOverlay>();
        o.group = go.AddComponent<CanvasGroup>();
        o.group.alpha = 0f;
        BreezStyle.FindFonts(null, out o.Regular, out o.Bold);

        var dim = BreezStyle.Rect(go.transform, "Dim", 0, 0, 0, 0);
        dim.anchorMin = Vector2.zero;
        dim.anchorMax = Vector2.one;
        dim.gameObject.AddComponent<Image>().color = BreezStyle.Dim;      // กันแตะทะลุไปปุ่มข้างหลังด้วย
        o.Card = BreezStyle.Box(go.transform, "Card", Color.white, 0, 0, w, h, 52, true).rectTransform;
        return o;
    }

    public TextMeshProUGUI Label(Transform parent, string name, string text, bool bold, float size, Color color, float x, float y, float w, float h) =>
        BreezStyle.Text(parent, name, text, bold ? Bold : Regular, size, color, x, y, w, h);

    public Button Button(string label, bool primary, float x, float y, float w, System.Action click)
    {
        var b = BreezStyle.Button(Card, label, label, Bold, primary ? BreezStyle.Green : BreezStyle.GreenSoft, primary ? Color.white : BreezStyle.GreenDeep,
                                  x, y, w, BreezStyle.ButtonHeight);
        b.gameObject.AddComponent<BreezButtonFx>().breathe = primary;
        b.onClick.AddListener(() => { BreezAudio.Play("ui_click"); click(); });
        return b;
    }

    public void Close() => closing = true;

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.034f);
        t = Mathf.MoveTowards(t, closing ? 0f : 1f, dt / 0.25f);
        float e = 1f - Mathf.Pow(1f - t, 3f);
        group.alpha = e;
        Card.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, e);
        if (closing && t <= 0f) Destroy(gameObject);
    }
}
