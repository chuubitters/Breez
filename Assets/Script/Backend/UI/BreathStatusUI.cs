using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// ป้าย "status : หายใจเข้า / หายใจออก" ใช้ได้ทุกหน้าเกม
// - เป่า (ค่าจาก ESP32 >= threshold) หรือกดลูกศรขึ้น = หายใจออก
// - ไม่เป่า = หายใจเข้า
// ลาก prefab Assets/Prefabs/Breez/BreathStatus.prefab ใส่ Canvas ได้เลย
// (สร้างด้วยเมนู Breez > Create Status Elements)
// =====================================================================
public class BreathStatusUI : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("ไม่ใส่ก็ได้ จะหาใน scene ให้เอง")]
    public BreathReceiver breathReceiver;
    [Range(0, 100)] public int threshold = 50;
    [Tooltip("ต้องต่ำกว่า threshold เท่านี้ถึงจะกลับเป็นหายใจเข้า (กันกระพริบ)")]
    [Range(0, 50)] public int hysteresis = 10;
    [Tooltip("สถานะต้องคงที่นานเท่านี้ (วินาที) ก่อนเปลี่ยนข้อความ")]
    public float holdTime = 0.12f;
    public bool arrowKeyAlsoExhales = true;

    [Header("Text")]
    public TMP_Text label;
    // บอกเฉพาะสิ่งที่เซนเซอร์รู้จริง (เป่า / ไม่เป่า) จะได้ไม่ขัดกับจังหวะ "กลั้น" ที่เกมบอก
    const string BlowText = "กำลังเป่า", IdleText = "ยังไม่ได้เป่า", OfflineText = "ยังไม่ได้ต่อเครื่อง";

    [Header("Look (ไม่บังคับ)")]
    public Image background;
    public Color inhaleColor = Color.white;
    public Color exhaleColor = new Color32(232, 243, 250, 255);
    [Tooltip("แถบแสดงแรงเป่า (Image แบบ Filled) ไม่ใส่ก็ได้")]
    public Image levelFill;
    public Color offlineColor = new Color32(0xFC, 0xE3, 0xE8, 255);
    public float pulseScale = 1.05f;

    /// <summary>true = กำลังหายใจออก (เป่าอยู่)</summary>
    public bool IsExhaling { get; private set; }
    public int Level => breathReceiver != null ? breathReceiver.breathLevel : 0;

    bool pending;
    float pendingSince;
    float pulse;
    float shownLevel;
    bool online;

    void Awake()
    {
        if (breathReceiver == null) breathReceiver = FindObjectOfType<BreathReceiver>();
        Render();
    }

    void Update()
    {
        if (breathReceiver == null) breathReceiver = FindObjectOfType<BreathReceiver>();

        if (online != GadgetGate.Connected) Render();

        int level = Level;
        bool arrow = arrowKeyAlsoExhales && Input.GetKey(KeyCode.UpArrow);
        bool raw = arrow || (IsExhaling ? level >= threshold - hysteresis : level >= threshold);

        if (raw != IsExhaling)
        {
            if (!pending) { pending = true; pendingSince = Time.unscaledTime; }
            if (Time.unscaledTime - pendingSince >= holdTime)
            {
                IsExhaling = raw;
                pending = false;
                pulse = 1f;
                Render();
            }
        }
        else pending = false;

        // แอนิเมชันเล็กๆ ตอนเปลี่ยนสถานะ + แถบแรงเป่า
        if (pulse > 0f)
        {
            pulse = Mathf.Max(0f, pulse - Time.unscaledDeltaTime * 4f);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, pulseScale, Mathf.Sin(pulse * Mathf.PI));
        }
        if (levelFill != null)
        {
            float target = arrow ? 1f : level / 100f;
            shownLevel = Mathf.Lerp(shownLevel, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f));
            levelFill.fillAmount = shownLevel;
        }
    }

    void Render()
    {
        online = GadgetGate.Connected;
        if (label != null) label.text = "<b>" + (IsExhaling ? BlowText : online ? IdleText : OfflineText) + "</b>";
        if (background != null) background.color = IsExhaling ? exhaleColor : online ? inhaleColor : offlineColor;
    }
}
