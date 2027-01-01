using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================================================
// ปรับ UI ทุก scene ให้พอดีกับจอทุกขนาด (ทำงานเองตอนเล่น ไม่ต้องกดเมนู ไม่แก้ไฟล์ scene)
//   ทุกหน้าออกแบบบนเฟรม 1920x1080:
//   • ปุ่ม/ข้อความ/การ์ด : อยู่ในเฟรม 16:9 กลางจอเสมอ => บนจอยาวแบบ iPhone ไม่โดนรอยบาก/มุมโค้ง
//   • พื้นหลังเต็มจอ     : ขยายให้เต็มจอจริง ไม่เหลือขอบว่าง
//   • พื้นหญ้า           : ยืดเต็มความกว้าง
//   • ดอกไม้/เมฆริมจอ    : เลื่อนออกไปชิดขอบจอจริง
// จอ 16:9 (เช่น 1920x1080) จะได้หน้าตาเหมือนที่ออกแบบไว้ทุกอย่าง
// =====================================================================
[DisallowMultipleComponent]
public class BreezScreenFit : MonoBehaviour
{
    public static readonly Vector2 Design = new Vector2(1920f, 1080f);
    const float SideX = 300f;      // ของตกแต่งที่ห่างกลางจอเกินนี้ = ของริมจอ

    enum Kind { Content, Cover, Strip, Side }

    class Item
    {
        public RectTransform rt;
        public Kind kind;
        public Vector2 center, size, shown;
        public FloatingUI floating;
    }

    Canvas canvas;
    readonly List<Item> items = new List<Item>();
    Vector2 lastPixels;

    // ---------------- เริ่มทำงานทุก scene ----------------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;      // เล่นด้วยลมหายใจ ไม่ได้แตะจอ => กันจอดับเอง
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        FitScene(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FitScene(scene);

    static void FitScene(Scene scene)
    {
        if (!scene.IsValid()) return;
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var scaler in root.GetComponentsInChildren<CanvasScaler>(true))
            {
                var c = scaler.GetComponent<Canvas>();
                if (c == null || !c.isRootCanvas || c.renderMode == RenderMode.WorldSpace) continue;
                if (scaler.GetComponent<BreezScreenFit>() != null || scaler.GetComponent<BreezOverlay>() != null) continue;
                scaler.gameObject.AddComponent<BreezScreenFit>();
                BreezMobileTheme.Apply(scaler.gameObject);      // ฟอนต์/ปุ่มตามมาตรฐาน
                BreezEnter.Play(scaler.transform);              // แล้วค่อยๆ ปรากฏ
                var view = scaler.GetComponentInChildren<MoodTrackingView>();
                if (view != null) BreezEnter.Play(view.transform);
            }
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.sprite != null && sr.sprite.bounds.size.x >= 17.7f && sr.GetComponent<BreezWorldFit>() == null)
                    sr.gameObject.AddComponent<BreezWorldFit>();
        }
    }

    /// <summary>ให้ Canvas ใช้เฟรม 1920x1080 และไม่มีส่วนไหนของเฟรมล้นจอ</summary>
    public static void SetupScaler(CanvasScaler s)
    {
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = Design;
        s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
    }

    // ---------------- ต่อ 1 Canvas ----------------
    void Awake()
    {
        canvas = GetComponent<Canvas>();
        var scaler = GetComponent<CanvasScaler>();
        SetupScaler(scaler);
        // ปิด-เปิด = ให้ CanvasScaler คำนวณทันที (ก่อน Start ของสคริปต์เกม)
        if (scaler.enabled) { scaler.enabled = false; scaler.enabled = true; }
        Collect(transform, true);
        Apply();
    }

    void Update()
    {
        if (canvas.pixelRect.size != lastPixels) Apply();      // หมุนจอ / เปลี่ยนขนาดหน้าต่าง
    }

    void Collect(Transform parent, bool top)
    {
        foreach (Transform t in parent)
        {
            var rt = t as RectTransform;
            if (rt == null) continue;

            if (rt.anchorMin != rt.anchorMax)
            {
                // แผงเต็มจอ => ดูของข้างใน
                if (rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one) Collect(rt, false);
                continue;
            }

            // ยึดมุมจอ => เปลี่ยนเป็นยึดกลางจอที่ตำแหน่งเดิมในเฟรม 1920x1080
            Vector2 a = rt.anchorMin, half = new Vector2(0.5f, 0.5f);
            Vector2 pos = rt.anchoredPosition + Vector2.Scale(a - half, Design);
            rt.anchorMin = rt.anchorMax = half;

            var it = new Item { rt = rt, size = rt.sizeDelta, floating = rt.GetComponent<FloatingUI>() };
            it.center = pos + Vector2.Scale(half - rt.pivot, it.size);
            it.shown = pos;
            it.kind = KindOf(rt, it, top);
            rt.anchoredPosition = pos;
            if (it.kind != Kind.Content) items.Add(it);
        }
    }

    /// <summary>ภาพตกแต่ง/พื้นหลัง (ไม่ใช่ปุ่ม และไม่มีของข้างใน)</summary>
    public static bool IsDeco(RectTransform rt) =>
        rt.childCount == 0 && rt.GetComponent<Image>() != null && rt.GetComponent<Selectable>() == null;

    static Kind KindOf(RectTransform rt, Item it, bool top)
    {
        if (!IsDeco(rt)) return Kind.Content;
        if (it.size.x >= Design.x - 130f) return it.size.y >= Design.y - 60f ? Kind.Cover : Kind.Strip;
        bool moves = top || it.floating != null || rt.GetComponent<FlowerResultIcon>() != null;
        return moves && Mathf.Abs(it.center.x) >= SideX ? Kind.Side : Kind.Content;
    }

    void Apply()
    {
        Vector2 px = canvas.pixelRect.size;
        if (px.x < 1f || px.y < 1f) return;
        lastPixels = px;
        float scale = Mathf.Min(px.x / Design.x, px.y / Design.y);
        float w = px.x / scale, h = px.y / scale;              // ขนาด Canvas จริง (>= 1920x1080)
        float wide = w / Design.x, cover = Mathf.Max(wide, h / Design.y), extra = (w - Design.x) * 0.5f;

        foreach (var it in items)
        {
            if (it.rt == null) continue;
            Vector2 size = it.size, center = it.center;
            switch (it.kind)
            {
                case Kind.Cover: size *= cover; center *= cover; break;
                case Kind.Strip: size.x *= wide; break;
                case Kind.Side: center.x += center.x > 0f ? extra : -extra; break;
            }
            Vector2 pos = center - Vector2.Scale(new Vector2(0.5f, 0.5f) - it.rt.pivot, size);
            it.rt.sizeDelta = size;
            it.rt.anchoredPosition += pos - it.shown;
            if (it.floating != null) it.floating.MoveBase(pos - it.shown);
            it.shown = pos;
        }
    }
}
