using UnityEngine;
using UnityEngine.UI;

// วงกลมเล็กๆ กระจายออกรอบจุดที่แตะ (เช่น เลือกอารมณ์)  BreezBurst.Play(icon, สี);
public class BreezBurst : MonoBehaviour
{
    const int Count = 10;
    const float Duration = 0.7f;
    readonly RectTransform[] dots = new RectTransform[Count];
    readonly Image[] images = new Image[Count];
    Color color;
    float t;

    public static void Play(RectTransform at, Color color)
    {
        var rt = BreezStyle.Rect(at, "Burst", 0, 0, 10, 10);
        var b = rt.gameObject.AddComponent<BreezBurst>();
        b.color = color;
        for (int i = 0; i < Count; i++)
        {
            float s = i % 2 == 0 ? 20f : 13f;
            b.images[i] = BreezStyle.Box(rt, "Dot", color, 0, 0, s, s);
            b.dots[i] = b.images[i].rectTransform;
        }
    }

    void Update()
    {
        t += Time.unscaledDeltaTime / Duration;
        float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
        for (int i = 0; i < Count; i++)
        {
            float a = i * Mathf.PI * 2f / Count + 0.3f;
            dots[i].anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Lerp(40f, i % 2 == 0 ? 125f : 95f, e);
            var c = color;
            c.a = 1f - Mathf.Clamp01(t);
            images[i].color = c;
        }
        if (t >= 1f) Destroy(gameObject);
    }
}
