using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// ตอนเปิดหน้า: ปุ่ม/การ์ด/หัวข้อ ค่อยๆ เลื่อนขึ้นมาทีละชิ้น (เสร็จแล้วลบตัวเอง)
// =====================================================================
[DisallowMultipleComponent]
public class BreezEnter : MonoBehaviour
{
    const float Rise = 46f, Duration = 0.45f, Stagger = 0.06f;
    public float delay;
    RectTransform rt;
    CanvasGroup group;
    float t, offset;

    /// <summary>ใส่ให้ลูกชั้นแรกของ Canvas เรียงจากบนซ้ายไปขวาล่าง</summary>
    public static void Play(Transform canvas)
    {
        var list = new List<RectTransform>();
        foreach (Transform c in canvas)
        {
            var r = c as RectTransform;
            if (r == null || !r.gameObject.activeSelf || r.anchorMin != r.anchorMax || BreezScreenFit.IsDeco(r)) continue;
            if (r.GetComponent<Graphic>() == null || r.GetComponent<CanvasGroup>() != null || r.GetComponent<BreezEnter>() != null) continue;
            list.Add(r);
        }
        list.Sort((a, b) => Order(a).CompareTo(Order(b)));
        for (int i = 0; i < list.Count; i++) list[i].gameObject.AddComponent<BreezEnter>().delay = 0.08f + Mathf.Min(i, 8) * Stagger;
    }

    static float Order(RectTransform r) => r.anchoredPosition.x * 0.5f - r.anchoredPosition.y;

    void Awake()
    {
        rt = (RectTransform)transform;
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        Move(-Rise);
    }

    void Move(float to)
    {
        rt.anchoredPosition += new Vector2(0f, to - offset);      // บวกส่วนต่าง => ไม่ชนกับสคริปต์อื่นที่ขยับตำแหน่ง
        offset = to;
    }

    void Update()
    {
        t += Mathf.Min(Time.unscaledDeltaTime, 0.034f);
        float p = Mathf.Clamp01((t - delay) / Duration);
        float e = 1f - Mathf.Pow(1f - p, 3f);
        group.alpha = e;
        Move(-Rise * (1f - e));
        if (p >= 1f) Destroy(this);
    }

    void OnDestroy()
    {
        if (rt != null) Move(0f);
        if (group != null) Destroy(group);
    }
}
