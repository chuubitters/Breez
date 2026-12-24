using UnityEngine;

// การ์ดผลลัพธ์: ค่อยๆ เด้งขึ้นมาตอนแสดง (ทำงานแม้ Time.timeScale = 0)
public class ResultCardPop : MonoBehaviour
{
    public float duration = 0.35f;
    CanvasGroup group;
    float t;

    void OnEnable()
    {
        t = 0f;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        Apply();
    }

    void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / Mathf.Max(0.01f, duration));
        Apply();
    }

    void Apply()
    {
        float k = 1f - Mathf.Pow(1f - t, 3f);
        float s = Mathf.Lerp(0.9f, 1f, k) + Mathf.Sin(k * Mathf.PI) * 0.03f;
        transform.localScale = Vector3.one * s;
        if (group != null) group.alpha = k;
    }
}
