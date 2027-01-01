using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================================================
// หน้าแนะนำครั้งแรก (แสดงที่หน้า Home 1 ครั้งต่อบัญชี) — ฉบับร่าง รอตัวเครื่องเสร็จ
//   1 ต้อนรับ  ->  2 ต่อเครื่อง (สถานะจริง)  ->  3 ลองเป่า (วงกลมขยายตามแรงเป่า)
// แก้ข้อความ / รูปเครื่องได้ใน ShowPage และ DrawGadget
// =====================================================================
public class BreezIntro : MonoBehaviour
{
    const int Pages = 3;
    static string DoneKey => "breez_intro_done_" + (BreezBackend.Instance.UserId ?? "guest");

    BreezOverlay ui;
    TMP_Text title, body, nextLabel, status;
    Image pill, blow;
    RectTransform art;
    readonly Image[] dots = new Image[Pages];
    BreathReceiver[] receivers = new BreathReceiver[0];
    Sprite logo;
    int page;
    float level, held, nextScan;
    bool blown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != BreezConfig.HomeScene || !BreezBackend.Instance.IsLoggedIn) return;
        if (PlayerPrefs.GetInt(DoneKey, 0) == 0) Show();
    }

    public static void Show()
    {
        Sprite logo = null;
        foreach (var i in FindObjectsOfType<Image>())
            if (i.name == "logo") logo = i.sprite;
        var ui = BreezOverlay.Create("BreezIntro", 1180, 820);
        var intro = ui.gameObject.AddComponent<BreezIntro>();
        intro.ui = ui;
        intro.logo = logo;
        intro.Build();
    }

    void Build()
    {
        var c = ui.Card;
        title = ui.Label(c, "Title", "", true, BreezStyle.Title, BreezStyle.Ink, 0, -46, 1080, 90);
        body = ui.Label(c, "Body", "", false, BreezStyle.Body, BreezStyle.Ink, 0, -138, 1080, 110);
        for (int i = 0; i < Pages; i++) dots[i] = BreezStyle.Box(c, "Dot" + i, BreezStyle.GreenSoft, (i - 1) * 40, -226, 20, 20);
        ui.Button("ข้าม", false, -236, -320, 440, Finish);
        nextLabel = ui.Button("ถัดไป", true, 236, -320, 440, Next).GetComponentInChildren<TMP_Text>();
        ShowPage(0);
    }

    void Next()
    {
        if (page + 1 < Pages) ShowPage(page + 1);
        else Finish();
    }

    void Finish()
    {
        PlayerPrefs.SetInt(DoneKey, 1);
        PlayerPrefs.Save();
        ui.Close();
    }

    public void ShowPage(int p)
    {
        page = p;
        if (art != null) Destroy(art.gameObject);
        art = BreezStyle.Rect(ui.Card, "Art", 0, 200, 600, 360);
        pill = null; status = null; blow = null;
        for (int i = 0; i < Pages; i++) dots[i].color = i == p ? BreezStyle.Green : BreezStyle.GreenSoft;
        nextLabel.text = p == Pages - 1 ? "เริ่มเลย" : "ถัดไป";

        switch (p)
        {
            case 0:
                title.text = "ยินดีต้อนรับ";
                body.text = "ฝึกหายใจผ่านเกมสั้นๆ\nเล่นด้วยลมหายใจของคุณเอง";
                var img = BreezStyle.Rect(art, "Logo", 0, 0, 640, 180).gameObject.AddComponent<Image>();
                img.sprite = logo;
                img.enabled = logo != null;
                img.preserveAspect = true;
                break;
            case 1:
                title.text = "ต่อ Breath Gadget";
                DrawGadget(art, 0, 46);
                pill = BreezStyle.Box(art, "StatusPill", BreezStyle.PinkSoft, 0, -150, 480, 72);
                status = ui.Label(pill.transform, "Status", "", true, BreezStyle.Small, BreezStyle.PinkInk, 0, 0, 440, 60);
                break;
            default:
                title.text = "ลองเป่าเบาๆ";
                BreezStyle.Box(art, "Target", BreezStyle.Tile, 0, 0, 340, 340, 170);
                blow = BreezStyle.Box(art, "Blow", BreezStyle.GreenSoft, 0, 0, 340, 340, 170);
                level = held = 0f;
                blown = false;
                break;
        }
        Refresh();
    }

    // ภาพเครื่องแบบง่าย: ตัวเครื่องมุมมน + จอกลม + รูไมค์ (เปลี่ยนเป็นรูปจริงเมื่อเครื่องเสร็จ)
    static void DrawGadget(Transform parent, float x, float y)
    {
        var b = BreezStyle.Box(parent, "Gadget", new Color32(0xF8, 0xC9, 0xD4, 255), x, y, 210, 270, 60);
        BreezStyle.Box(b.transform, "Screen", Color.white, 0, 30, 156, 156, 78);
        BreezStyle.Box(b.transform, "Face", new Color32(0xD3, 0xE6, 0xB4, 255), 0, 30, 96, 96, 48);
        for (int i = -1; i <= 1; i++) BreezStyle.Box(b.transform, "Mic", BreezStyle.PinkInk, i * 24, -92, 12, 12, 6);
    }

    void Update()
    {
        if (page == Pages - 1) Blow();
        Refresh();
    }

    void Blow()
    {
        if (Time.unscaledTime >= nextScan) { nextScan = Time.unscaledTime + 1f; receivers = FindObjectsOfType<BreathReceiver>(); }
        float raw = Input.GetKey(KeyCode.UpArrow) ? 100f : 0f;
        foreach (var r in receivers) if (r != null) raw = Mathf.Max(raw, r.breathLevel);
        level = Mathf.Lerp(level, raw, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 8f));
        held = raw >= 50f ? held + Time.unscaledDeltaTime : 0f;
        if (!blown && held > 0.5f)
        {
            blown = true;
            BreezAudio.Play("flower_bloom");
            BreezBurst.Play(art, BreezStyle.Green);
        }
        blow.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, blown ? 1f : level / 100f);
        if (blown) blow.color = BreezStyle.Green;
    }

    void Refresh()
    {
        if (page == 1)
        {
            body.text = GadgetGate.Connected ? "ต่อเครื่องเรียบร้อย ไปต่อได้เลย" : GadgetGate.Hint();
            GadgetGate.PaintStatus(pill, status);
        }
        else if (page == Pages - 1)
            body.text = blown ? "เยี่ยมมาก! พร้อมเริ่มฝึกแล้ว"
                : GadgetGate.Connected ? "เป่าใส่เครื่องให้วงกลมขยายจนเต็ม"
                : "ยังไม่ได้ต่อเครื่อง กดเริ่มเลยก่อนได้";
    }
}
