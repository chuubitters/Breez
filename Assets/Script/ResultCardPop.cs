using UnityEngine;

// การ์ดผลลัพธ์: ค่อยๆ เด้งขึ้นมาตอนแสดง (ทำงานแม้ Time.timeScale = 0)
public class ResultCardPop : MonoBehaviour
{
    public float duration = 0.35f;
    CanvasGroup group;
    float t;

    // ตัวเลขหลักนับขึ้น (เฉพาะค่าที่เป็นจำนวนเต็ม และเกมไม่ได้นับเองอยู่แล้ว)
    TMPro.TMP_Text hero;
    int heroValue;
    float heroTime;
    string heroShown;

    void OnEnable()
    {
        t = 0f;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        hero = null;
        heroTime = -1f;
        Apply();
    }

    void CountUp()
    {
        if (heroTime < 0f)
        {
            heroTime = 0f;
            var box = transform.Find("Hero");
            if (box != null)
                foreach (var x in box.GetComponentsInChildren<TMPro.TMP_Text>())
                    if (int.TryParse(x.text, out heroValue) && heroValue > 1) { hero = x; heroShown = x.text; }
        }
        if (hero == null) return;
        if (hero.text != heroShown) { hero = null; return; }          // เกมเปลี่ยนค่าเอง => ปล่อยให้เกมจัดการ
        heroTime = Mathf.Min(1f, heroTime + Time.unscaledDeltaTime / 0.9f);
        heroShown = Mathf.RoundToInt(heroValue * (1f - Mathf.Pow(1f - heroTime, 3f))).ToString();
        hero.text = heroShown;
        if (heroTime >= 1f) hero = null;
    }

    void Update()
    {
        CountUp();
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
