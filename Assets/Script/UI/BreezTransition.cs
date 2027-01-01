using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================================================
// เปลี่ยนหน้าแบบเฟดนุ่มๆ:  BreezTransition.Load("Mode");
// คืนค่า Time.timeScale ให้ด้วย (บางเกมหยุดเวลาไว้ตอนจบ)
// =====================================================================
public class BreezTransition : MonoBehaviour
{
    const float OutTime = 0.18f, InTime = 0.3f;
    static BreezTransition inst;
    CanvasGroup group;
    bool busy;

    /// <param name="instant">ปิดจอทันที (เช่น ข้ามหน้า Login ตอนเปิดแอป)</param>
    public static void Load(string scene, bool instant = false)
    {
        void Go() => Ensure().Begin(() => SceneManager.LoadScene(scene), instant);
        if (GadgetGate.ShouldAsk(scene)) GadgetGate.Show(Go);      // เกมที่ต้องเป่า แต่ยังไม่ได้ต่อเครื่อง
        else Go();
    }
    public static void Load(int index) => Ensure().Begin(() => SceneManager.LoadScene(index), false);

    static BreezTransition Ensure()
    {
        if (inst != null) return inst;
        var go = new GameObject("BreezTransition", typeof(RectTransform));
        DontDestroyOnLoad(go);
        var c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 30000;
        go.AddComponent<GraphicRaycaster>();
        var img = go.AddComponent<Image>();
        img.color = new Color32(0xFF, 0xFA, 0xEE, 255);
        inst = go.AddComponent<BreezTransition>();
        inst.group = go.AddComponent<CanvasGroup>();
        inst.group.alpha = 0f;
        inst.group.blocksRaycasts = false;
        return inst;
    }

    void Begin(System.Action load, bool instant)
    {
        if (busy) return;                      // กดซ้ำระหว่างเปลี่ยนหน้า
        busy = true;
        StartCoroutine(Run(load, instant));
    }

    IEnumerator Run(System.Action load, bool instant)
    {
        group.blocksRaycasts = true;
        if (!instant)
            for (float t = 0f; t < OutTime; t += Step) { group.alpha = t / OutTime; yield return null; }
        group.alpha = 1f;
        Time.timeScale = 1f;
        load();
        yield return null;
        yield return null;
        busy = false;
        group.blocksRaycasts = false;
        for (float t = 0f; t < InTime && !busy; t += Step) { group.alpha = 1f - t / InTime; yield return null; }
        if (!busy) group.alpha = 0f;
    }

    static float Step => Mathf.Min(Time.unscaledDeltaTime, 0.034f);      // เฟรมแรกหลังโหลดมักกระตุก
}
