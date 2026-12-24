using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// Breez > จัดหน้าผลลัพธ์ทุกเกม   (กดซ้ำได้)
//   การ์ดผลลัพธ์แบบเดียวกันทุกเกม เรียงตามความสำคัญ:
//     1) ป้ายชื่อโหมด  2) คำชม  3) ตัวเลขหลัก (ใหญ่ที่สุด บนพื้นเขียวอ่อน)
//     4) ตัวเลขรอง เป็นช่องเรียงกัน  5) รายละเอียดเพิ่ม (ดอกไม้แต่ละสี / หมายเหตุ)
//     6) ปุ่ม: "เล่นอีกครั้ง" = ปุ่มหลักสีเขียว, "หน้าหลัก" = ปุ่มรองสีเขียวอ่อน
//   ใช้ข้อความเดิมที่เกมเขียนค่าลงไป (ย้ายเข้าการ์ดใหม่) ปุ่มเดิมยังทำงานเหมือนเดิม
//   Power Release · Breathe & Focus · Calm Flow · Soundscape (ทุกฉาก)
// =====================================================================
public static class BreezResultRestyle
{
    const string CardName = "BreezResultCard";
    const float W = 880f, Inner = 780f, Pad = 44f;

    class Spec
    {
        public string mode, title;
        public Transform root;
        public TMP_Text subtitle, hero, note;
        public string heroLabel;
        public List<(TMP_Text text, string label)> stats = new List<(TMP_Text, string)>();
        public RectTransform extra;
        public System.Action<RectTransform> onCard;
        public bool pop = true;
        public List<GameObject> keep = new List<GameObject>();
    }

    [MenuItem("Breez/จัดหน้าผลลัพธ์ทุกเกม")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        string previous = EditorSceneManager.GetActiveScene().path;
        var log = new System.Text.StringBuilder();

        foreach (var s in EditorBuildSettings.scenes)
        {
            if (!s.enabled || !File.Exists(s.path)) continue;
            var scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
            var specs = new List<Spec>();

            foreach (var gm in Object.FindObjectsOfType<PWGameManager>(true))
            {
                if (gm.gameOverPanel == null) continue;
                if (gm.resultText != null) gm.resultText.gameObject.SetActive(false);
                var sp = new Spec { mode = "Power Release", title = "เก่งมาก!", root = gm.gameOverPanel.transform, hero = gm.finalScoreText, heroLabel = "คะแนน" };
                sp.stats.Add((gm.timeTakenText, "เวลาที่ใช้ (นาที)"));
                sp.stats.Add((gm.balloonsResultText, "ลูกโป่งที่เป่าแตก"));
                specs.Add(sp);
            }
            foreach (var gm in Object.FindObjectsOfType<BFGameManager>(true))
            {
                if (gm.gameOverPanel == null) continue;
                var sp = new Spec { mode = "Breathe & Focus", title = "เยี่ยมมาก!", root = gm.gameOverPanel.transform, hero = gm.resultScoreText, heroLabel = "คะแนน" };
                sp.stats.Add((gm.resultTimeText, "เวลาที่เล่น"));
                sp.stats.Add((gm.resultObstacleText, "ดอกไม้ที่เก็บได้"));
                foreach (var t in gm.gameOverPanel.GetComponentsInChildren<RectTransform>(true))
                    if (t.name == "FlowerRow") { sp.extra = t; break; }
                specs.Add(sp);
            }
            foreach (var gm in Object.FindObjectsOfType<CalmFlowGame>(true))
            {
                if (gm.summaryPanel == null) continue;
                var sp = new Spec { mode = "Calm Flow", title = "สวนของคุณสวยมาก", root = gm.summaryPanel.transform, subtitle = gm.summarySubtitle, hero = gm.flowersGrownText, heroLabel = "ดอกไม้ที่ปลูกได้ (ดอก)" };
                sp.stats.Add((gm.largestFlowerText, "ดอกที่บานมากสุด"));
                sp.stats.Add((gm.longestExhaleText, "หายใจออกนานสุด"));
                sp.stats.Add((gm.totalExhaleText, "หายใจออกรวม"));
                specs.Add(sp);
            }
            foreach (var ui in Object.FindObjectsOfType<SoundscapeResultUI>(true))
            {
                var sp = new Spec { mode = Path.GetFileNameWithoutExtension(s.path), title = "ผ่อนคลายแล้ว", root = ui.transform, hero = ui.timeText, heroLabel = "เวลาที่ฝึก", note = ui.noteText, pop = false };
                sp.stats.Add((ui.cyclesText, "หายใจเข้า-ออกครบ"));
                sp.stats.Add((ui.exhaleText, "เวลาหายใจออกรวม"));
                var dim = ui.transform.Find("Dim");
                if (dim != null) sp.keep.Add(dim.gameObject);
                sp.onCard = card => { Undo.RecordObject(ui, "Result"); ui.card = card; EditorUtility.SetDirty(ui); };
                specs.Add(sp);
            }

            foreach (var sp in specs) Build(sp);
            if (specs.Count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                log.AppendLine($"✓ {Path.GetFileNameWithoutExtension(s.path)}");
            }
        }
        if (!string.IsNullOrEmpty(previous) && File.Exists(previous)) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        EditorUtility.DisplayDialog("Breez", "จัดหน้าผลลัพธ์แล้ว\n\n" + log +
            "\nเรียง: ชื่อโหมด → คำชม → ตัวเลขหลัก → ตัวเลขรอง → ปุ่ม\nปุ่ม \"เล่นอีกครั้ง\" สีเขียว (หลัก) · \"หน้าหลัก\" สีเขียวอ่อน (รอง)", "OK");
    }

    // ---------------------------------------------------------------
    static void Build(Spec sp)
    {
        var root = sp.root;
        var fields = new List<Transform>();
        foreach (Component c in new Component[] { sp.hero, sp.subtitle, sp.note }) if (c != null) fields.Add(c.transform);
        foreach (var st in sp.stats) if (st.text != null) fields.Add(st.text.transform);
        if (sp.extra != null) fields.Add(sp.extra);

        // ปุ่มเดิม
        Button replay = null, home = null;
        foreach (var b in root.GetComponentsInChildren<Button>(true))
        {
            string key = (b.name + " " + LabelOf(b)).ToLowerInvariant();
            if (replay == null && (key.Contains("replay") || key.Contains("อีกครั้ง") || key.Contains("restart") || key.Contains("rp"))) replay = b;
            else if (home == null && (key.Contains("home") || key.Contains("หลัก") || key.Contains("hom") || key.Contains("เสร็จ"))) home = b;
        }

        // กดซ้ำ: เอาของออกจากการ์ดเก่าก่อน แล้วลบการ์ดเก่า
        var old = root.Find(CardName);
        if (old != null)
        {
            foreach (var f in fields) if (f.IsChildOf(old)) Undo.SetTransformParent(f, root, "Result");
            foreach (var b in new[] { replay, home }) if (b != null && b.transform.IsChildOf(old)) Undo.SetTransformParent(b.transform, root, "Result");
            Undo.DestroyObjectImmediate(old.gameObject);
        }

        // ซ่อนของเดิมทั้งหมดในหน้าผลลัพธ์ (ยกเว้นพื้นหลังมืด)
        foreach (Transform c in root)
            if (!sp.keep.Contains(c.gameObject)) { Undo.RecordObject(c.gameObject, "Result"); c.gameObject.SetActive(false); }

        // พื้นหลังของหน้า: เขียวอมขาวโปร่ง
        var rootImg = root.GetComponent<Image>();
        if (rootImg != null) { Undo.RecordObject(rootImg, "Result"); rootImg.sprite = null; rootImg.color = new Color(0.96f, 0.97f, 0.94f, 0.88f); rootImg.raycastTarget = true; }

        // ---------- การ์ด ----------
        var cardImg = BreezUIKit.Img(root, CardName, BreezUIKit.Card, Color.white);
        var card = cardImg.rectTransform;
        cardImg.raycastTarget = true;
        BreezUIKit.SoftShadow(card.gameObject, 0.08f, 8f);
        float y = Pad;

        // 1) ป้ายชื่อโหมด
        var chip = BreezUIKit.Img(card, "ModeChip", BreezUIKit.Pill, BreezUIKit.PinkSoft);
        float chipW = Mathf.Clamp(sp.mode.Length * 17f + 64f, 200f, 420f);
        BreezUIKit.PlaceTop(chip.rectTransform, 0, y + 22, chipW, 44);
        var chipText = BreezUIKit.Text(chip.transform, "Text", sp.mode, BreezUIKit.Bold, 22, BreezUIKit.PinkInk);
        BreezUIKit.Stretch(chipText.rectTransform);
        y += 44 + 14;

        // 2) คำชม + คำอธิบาย
        var title = BreezUIKit.Text(card, "Title", sp.title, BreezUIKit.Bold, 52, BreezUIKit.Ink);
        BreezUIKit.PlaceTop(title.rectTransform, 0, y + 32, Inner, 64);
        y += 64 + 4;
        if (sp.subtitle != null)
        {
            Move(sp.subtitle, card, 0, y + 17, Inner, 34, BreezUIKit.Regular, 24, BreezUIKit.Grey);
            y += 34 + 6;
        }
        y += 10;

        // 3) ตัวเลขหลัก
        if (sp.hero != null)
        {
            var heroBg = BreezUIKit.Img(card, "Hero", BreezUIKit.Card, BreezUIKit.GreenSoft);
            BreezUIKit.PlaceTop(heroBg.rectTransform, 0, y + 95, Inner, 190);
            var lbl = BreezUIKit.Text(heroBg.transform, "Label", sp.heroLabel, BreezUIKit.Regular, 26, BreezUIKit.Grey);
            BreezUIKit.PlaceTop(lbl.rectTransform, 0, 34, Inner, 36);
            Move(sp.hero, heroBg.transform, 0, 115, Inner, 130, BreezUIKit.Bold, 112, BreezUIKit.GreenDeep);
            y += 190 + 18;
        }

        // 4) ตัวเลขรอง
        var stats = sp.stats.FindAll(s => s.text != null);
        if (stats.Count > 0)
        {
            const float gap = 16f;
            float tw = (Inner - gap * (stats.Count - 1)) / stats.Count;
            for (int i = 0; i < stats.Count; i++)
            {
                float x = -Inner / 2f + tw / 2f + i * (tw + gap);
                var tile = BreezUIKit.Img(card, "Stat" + i, BreezUIKit.Card, BreezUIKit.Tile);
                BreezUIKit.PlaceTop(tile.rectTransform, x, y + 70, tw, 140);
                var l = BreezUIKit.Text(tile.transform, "Label", stats[i].label, BreezUIKit.Regular, 22, BreezUIKit.Grey);
                BreezUIKit.PlaceTop(l.rectTransform, 0, 32, tw - 16, 32);
                Move(stats[i].text, tile.transform, 0, 88, tw - 16, 70, BreezUIKit.Bold, stats.Count > 2 ? 44 : 54, BreezUIKit.Ink);
            }
            y += 140 + 18;
        }

        // 5) รายละเอียดเพิ่ม
        if (sp.extra != null)
        {
            float ow = Mathf.Max(1f, sp.extra.rect.width), oh = Mathf.Max(1f, sp.extra.rect.height);
            float scale = Mathf.Min(1f, Inner / ow);
            Undo.SetTransformParent(sp.extra, card, "Result");
            BreezUIKit.PlaceTop(sp.extra, 0, y + oh * scale / 2f, ow, oh);
            sp.extra.localScale = Vector3.one * scale;
            var exImg = sp.extra.GetComponent<Image>();
            if (exImg != null) { Undo.RecordObject(exImg, "Result"); exImg.sprite = BreezUIKit.Card; exImg.type = Image.Type.Sliced; exImg.color = BreezUIKit.Tile; }
            sp.extra.gameObject.SetActive(true);
            y += oh * scale + 14;
        }
        if (sp.note != null)
        {
            Move(sp.note, card, 0, y + 16, Inner, 32, BreezUIKit.Regular, 22, BreezUIKit.Grey);
            y += 32 + 10;
        }

        // 6) ปุ่ม
        y += 8;
        if (replay == null) replay = NewButton(card, "ReplayButton", true);
        if (home == null) home = NewButton(card, "HomeButton", false);
        Undo.SetTransformParent(replay.transform, card, "Result");
        Undo.SetTransformParent(home.transform, card, "Result");
        BreezUIKit.StyleButton(replay, "เล่นอีกครั้ง", true, 360, 88, 32);
        BreezUIKit.StyleButton(home, "หน้าหลัก", false, 360, 88, 32);
        BreezUIKit.PlaceTop((RectTransform)replay.transform, -190, y + 44, 360, 88);
        BreezUIKit.PlaceTop((RectTransform)home.transform, 190, y + 44, 360, 88);
        replay.gameObject.SetActive(true); home.gameObject.SetActive(true);
        y += 88 + Pad;

        BreezUIKit.PlaceCenter(card, 0, 0, W, y);
        if (sp.pop && card.GetComponent<ResultCardPop>() == null) Undo.AddComponent<ResultCardPop>(card.gameObject);
        sp.onCard?.Invoke(card);
        card.SetAsLastSibling();
    }

    static void Move(TMP_Text t, Transform parent, float x, float yFromTop, float w, float h, TMP_FontAsset font, float size, Color color)
    {
        Undo.SetTransformParent(t.transform, parent, "Result");
        BreezUIKit.PlaceTop((RectTransform)t.transform, x, yFromTop, w, h);
        BreezUIKit.Style(t, font, size, color);
        EditorUtility.SetDirty(t);
    }

    static string LabelOf(Button b)
    {
        var t = b.GetComponentInChildren<TMP_Text>(true);
        var img = b.GetComponent<Image>();
        return (t != null ? t.text : "") + " " + (img != null && img.sprite != null ? img.sprite.name : "");
    }

    static Button NewButton(Transform parent, string name, bool replay)
    {
        var rt = BreezUIKit.Rect(parent, name);
        var img = rt.gameObject.AddComponent<Image>();
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var loader = rt.gameObject.AddComponent<SceneLoader>();
        if (replay) UnityEventTools.AddVoidPersistentListener(b.onClick, loader.ReloadCurrent);
        else UnityEventTools.AddStringPersistentListener(b.onClick, loader.LoadSceneByName, "Mode");
        return b;
    }
}
