using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// หน้า Mood Tracking & Weekly Summary
// หน้าตาสร้างโดย MoodTrackingView ตอนเปิดฉาก
// - เลือกอารมณ์วันนี้ (บันทึกลง mood_logs)
// - สรุป 7 วัน: จำนวน session, อารมณ์ที่พบบ่อย, จำนวนแต่ละเกม, streak, การเล่นล่าสุด
// =====================================================================
public class MoodTrackingScreen : MonoBehaviour
{
    [Serializable]
    public class MoodButton
    {
        public string mood;      // Lovely / Happy / Bored / Angry / Stress
        public Button button;
        public Image frame;      // กรอบที่เปลี่ยนสีตอนเลือก
        public Image icon;
    }

    [Serializable]
    public class RecentRow
    {
        public GameObject root;
        public TMP_Text title;
        public TMP_Text detail;
        public TMP_Text score;
    }

    [Header("Settings")]
    public int days = 7;
    public string backScene = "Mode";
    [Tooltip("แสดงชื่ออารมณ์เป็นภาษาไทย (ปิด = Lovely / Happy ... ตามดีไซน์)")]
    public bool thaiMoodNames = false;

    [Header("Top")]
    public Button backButton;
    public TMP_Text dateText;
    public TMP_Text statusText;

    [Header("Mood of the day")]
    public MoodButton[] moodButtons;
    public Color frameNormal = new Color32(226, 228, 220, 255);
    public Color frameSelected = new Color32(166, 203, 69, 255);

    [Header("Summary")]
    public TMP_Text sessionsText;
    public Image topMoodIcon;
    public TMP_Text topMoodText;
    public TMP_Text calmCountText;
    public TMP_Text powerCountText;
    public TMP_Text focusCountText;
    public TMP_Text streakText;

    [Header("Recent play")]
    public RecentRow[] recentRows;
    public TMP_Text emptyRecentText;

    [Header("History (ดูประวัติวันอื่น)")]
    public Button historyButton;
    [Tooltip("ลิงก์ See All (อารมณ์เฉลี่ย / เล่นล่าสุด) เปิดหน้าประวัติ")]
    public Button[] seeAllButtons;
    public DailyHistoryPanel historyPanel;

    PlayerSummary data;
    bool saving;

    void Awake() => MoodTrackingView.Build(this);      // หน้าตาใหม่ (แทนของเดิมในฉาก)

    void Start()
    {
        if (backButton != null) backButton.onClick.AddListener(GoBack);
        if (historyButton != null) historyButton.onClick.AddListener(OpenHistory);
        // See All: ปุ่มแรก (อารมณ์เฉลี่ย) = ประวัติอารมณ์, ปุ่มที่สอง (เล่นล่าสุด) = ประวัติการเล่น
        if (seeAllButtons != null)
            for (int i = 0; i < seeAllButtons.Length; i++)
            {
                if (seeAllButtons[i] == null) continue;
                var view = i == 0 ? DailyHistoryPanel.View.Moods : DailyHistoryPanel.View.Plays;
                seeAllButtons[i].onClick.AddListener(() => OpenHistory(view));
            }
        if (moodButtons != null)
            foreach (var mb in moodButtons)
            {
                var captured = mb.mood;
                if (mb.button != null) mb.button.onClick.AddListener(() => SelectMood(captured));
            }

        if (dateText != null) dateText.text = BreezText.LongDate(DateTime.Now);
        HighlightMood(null);
        Refresh();
    }

    public void GoBack()
    {
        if (!string.IsNullOrEmpty(backScene)) BreezTransition.Load(backScene);
    }

    public void OpenHistory() => OpenHistory(DailyHistoryPanel.View.Both);
    public void OpenMoodHistory() => OpenHistory(DailyHistoryPanel.View.Moods);
    public void OpenPlayHistory() => OpenHistory(DailyHistoryPanel.View.Plays);

    public void OpenHistory(DailyHistoryPanel.View view)
    {
        if (historyPanel != null) historyPanel.Open(DateTime.Now.Date, view);
    }

    public void Refresh() => Refresh(false);

    void Refresh(bool keepStatus)
    {
        if (!BreezBackend.Instance.IsLoggedIn) { SetStatus("กรุณาเข้าสู่ระบบ"); return; }
        if (!keepStatus) SetStatus(IdleHint);

        string body = Json.Obj("p_days", days > 0 ? Json.Num(days) : "null");
        BreezBackend.Instance.Rpc("my_summary", body, (ok, text) =>
        {
            if (!ok) { SetStatus(text); return; }
            try { data = JsonUtility.FromJson<PlayerSummary>(text); }
            catch (Exception e) { Debug.LogWarning("[Breez] Summary parse error: " + e.Message); return; }
            if (this == null) return; // ออกจาก scene ไปแล้ว
            Render();
        });
    }

    // ---------------- จำกัด 1 ครั้ง / 5 นาที ----------------
    const string IdleHint = "แตะหน้าอารมณ์เพื่อบันทึก";
    float nextTick;
    bool coolingShown;

    void Update()
    {
        if (Time.unscaledTime < nextTick) return;
        nextTick = Time.unscaledTime + 0.5f;
        int left = GameDataRecorder.MoodCooldownLeft();
        SetMoodButtonsInteractable(left <= 0 && !saving);
        if (left > 0) { if (!saving) SetStatus(GameDataRecorder.MoodCooldownText(left)); coolingShown = true; }
        else if (coolingShown) { coolingShown = false; SetStatus(IdleHint); }
    }

    void SetMoodButtonsInteractable(bool on)
    {
        if (moodButtons == null) return;
        foreach (var mb in moodButtons)
            if (mb.button != null && mb.button.interactable != on) mb.button.interactable = on;
    }

    public void SelectMood(string mood)
    {
        if (saving) return;
        int wait = GameDataRecorder.MoodCooldownLeft();
        if (wait > 0) { SetStatus(GameDataRecorder.MoodCooldownText(wait)); return; }
        saving = true;
        BreezAudio.Play("mood_select");
        HighlightMood(mood);
        foreach (var mb in moodButtons)
            if (mb.mood == mood && mb.icon != null) BreezBurst.Play(mb.icon.rectTransform, DailyHistoryPanel.MoodColor(mood));
        SetStatus("กำลังบันทึก...");

        GameDataRecorder.LogMood(mood, null, ok =>
        {
            saving = false;
            if (this == null) return;
            SetStatus(ok
                ? "บันทึกอารมณ์แล้ว · บันทึกครั้งถัดไปได้ในอีก 5 นาที"
                : "บันทึกแบบออฟไลน์ จะส่งเมื่อออนไลน์");
            nextTick = Time.unscaledTime + 3f;   // ให้เห็นข้อความ "บันทึกแล้ว" สักครู่ก่อนเริ่มนับถอยหลัง
            Refresh(true);
        });
    }

    // -----------------------------------------------------------------

    void Render()
    {
        var d = data;
        if (d == null) return;

        HighlightMood(string.IsNullOrEmpty(d.today_mood) ? null : d.today_mood);

        Set(sessionsText, Big(d.total_sessions.ToString(), "ครั้ง"));

        // อารมณ์ที่พบบ่อยที่สุด
        bool hasMood = !string.IsNullOrEmpty(d.top_mood);
        if (topMoodIcon != null)
        {
            topMoodIcon.enabled = hasMood;
            if (hasMood) topMoodIcon.sprite = IconFor(d.top_mood);
        }
        Set(topMoodText, hasMood ? (thaiMoodNames ? BreezText.Mood(d.top_mood) : Capitalize(d.top_mood)) : "ยังไม่มีข้อมูล");

        var c = d.mode_counts ?? new SummaryModeCounts();
        Set(calmCountText, Count("Calm Flow", c.calm));
        Set(powerCountText, Count("Power Release", c.power));
        Set(focusCountText, Count("Breathe & Focus", c.focus));

        Set(streakText, Big(d.streak_days.ToString(), "วัน"));

        // การเล่นล่าสุด
        int n = d.recent_sessions != null ? d.recent_sessions.Length : 0;
        if (recentRows != null)
            for (int i = 0; i < recentRows.Length; i++)
            {
                var row = recentRows[i];
                bool show = i < n;
                if (row.root != null) row.root.SetActive(show);
                if (!show) continue;

                var s = d.recent_sessions[i];
                Set(row.title, s.mode);
                Set(row.detail, Detail(s));
                Set(row.score, s.score > 0 ? s.score.ToString() : "—");
            }
        if (emptyRecentText != null) emptyRecentText.gameObject.SetActive(n == 0);
    }

    public static string Detail(SummarySession s)
    {
        string line1 = $"ใช้เวลา {BreezText.Clock(s.duration)} นาที";
        string line2 = BreezText.SessionResult(s);
        return string.IsNullOrEmpty(line2) ? line1 : line1 + "\n" + line2;
    }

    void HighlightMood(string mood)
    {
        if (moodButtons == null) return;
        foreach (var mb in moodButtons)
        {
            if (mb.frame == null) continue;
            bool selected = mood != null && string.Equals(mb.mood, mood, StringComparison.OrdinalIgnoreCase);
            mb.frame.color = selected ? Color.Lerp(DailyHistoryPanel.MoodColor(mb.mood), Color.white, 0.55f) : frameNormal;
            if (mb.button != null) mb.button.transform.localScale = selected ? Vector3.one * 1.06f : Vector3.one;
        }
    }

    Sprite IconFor(string mood)
    {
        if (moodButtons != null)
            foreach (var mb in moodButtons)
                if (string.Equals(mb.mood, mood, StringComparison.OrdinalIgnoreCase) && mb.icon != null)
                    return mb.icon.sprite;
        return null;
    }

    static string Capitalize(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1).ToLowerInvariant();

    static string Big(string number, string unit) => $"{number} <size={BreezStyle.Small}>{unit}</size>";
    static string Count(string mode, int n) => $"{mode}  <b>{n}</b>";

    static void Set(TMP_Text t, string v) { if (t != null) t.text = v; }
    void SetStatus(string v) { if (statusText != null) statusText.text = v; }
}
