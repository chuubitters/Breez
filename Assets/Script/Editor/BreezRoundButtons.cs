using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// Breez > ปุ่มกลมมนทุกปุ่ม (ทุกหน้า)   — กดซ้ำได้
//   เปลี่ยนพื้นหลังปุ่มที่เป็นสี่เหลี่ยม / มุมมนน้อย ให้เป็นปุ่มทรงแคปซูลมนสุด (pill)
//   • ปุ่มสี่เหลี่ยมยาว => แคปซูล, ปุ่มสี่เหลี่ยมจัตุรัส => วงกลม (ใช้ภาพเดียวกันแบบ 9-slice)
//   • คงสีเดิมของปุ่มไว้
//   • ไม่แตะปุ่มที่เป็นภาพวาดอยู่แล้ว (ปุ่มกลับ, ปุ่มเริ่ม, ปุ่มเลือกโหมด, ไอคอน) — ตรวจจากมุมภาพว่าโปร่งใสหรือไม่
//   ทำทุก scene ใน Build Settings + prefab ในโฟลเดอร์ Assets/Prefabs
// =====================================================================
public static class BreezRoundButtons
{
    static Sprite pill;
    static readonly Dictionary<string, bool> cornerCache = new Dictionary<string, bool>();

    [MenuItem("Breez/ปุ่มกลมมนทุกปุ่ม (ทุกหน้า)")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        pill = BreezStatusElementsBuilder.MakeSprite("ui_pill", BreezSpriteArt.RoundedRect(128, 63), 128, 63);
        cornerCache.Clear();

        string previous = EditorSceneManager.GetActiveScene().path;
        var log = new System.Text.StringBuilder();
        int total = 0;

        foreach (var s in EditorBuildSettings.scenes)
        {
            if (!s.enabled || !File.Exists(s.path)) continue;
            var scene = EditorSceneManager.OpenScene(s.path, OpenSceneMode.Single);
            int n = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var b in root.GetComponentsInChildren<Button>(true))
                    if (Round(b)) n++;
            if (n > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            total += n;
            log.AppendLine($"{Path.GetFileNameWithoutExtension(s.path)}: {n} ปุ่ม");
        }

        // prefab ที่มีปุ่ม
        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            int n = 0;
            foreach (var b in root.GetComponentsInChildren<Button>(true)) if (Round(b)) n++;
            if (n > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); log.AppendLine($"{Path.GetFileNameWithoutExtension(path)} (prefab): {n} ปุ่ม"); total += n; }
            PrefabUtility.UnloadPrefabContents(root);
        }

        if (!string.IsNullOrEmpty(previous) && File.Exists(previous)) EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
        EditorUtility.DisplayDialog("Breez", $"เปลี่ยนเป็นปุ่มกลมมนแล้ว {total} ปุ่ม\n\n{log}\nปุ่มที่เป็นภาพวาด (ปุ่มกลับ ปุ่มเริ่ม ปุ่มโหมด) มีทรงมนอยู่แล้ว จึงไม่เปลี่ยน", "OK");
    }

    /// <summary>เปลี่ยนพื้นปุ่มเป็นทรงแคปซูล ถ้ายังไม่มน</summary>
    static bool Round(Button b)
    {
        var img = b.targetGraphic as Image;
        if (img == null) img = b.GetComponent<Image>();
        if (img == null || !NeedsRound(img.sprite)) return false;

        Undo.RecordObject(img, "Round button");
        img.sprite = pill;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f;
        img.preserveAspect = false;
        EditorUtility.SetDirty(img);
        return true;
    }

    static bool NeedsRound(Sprite s)
    {
        if (s == null) return true;                                   // สี่เหลี่ยมเปล่า
        if (s == pill) return false;
        string path = AssetDatabase.GetAssetPath(s);
        if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/")) return true;   // ภาพในตัว Unity (UISprite/Background)
        string name = Path.GetFileNameWithoutExtension(path);
        if (name == "ui_pill" || name == "ui_circle") return false;
        if (name == "ui_card" || name == "ui_rounded") return true;   // มุมมนนิดเดียว => ทำให้มนสุด
        return CornerIsOpaque(path, s);                               // ภาพสี่เหลี่ยมมุมแหลม
    }

    // ภาพที่มุมทึบ = ปุ่มสี่เหลี่ยมมุมแหลม, มุมโปร่งใส = ภาพที่มีทรงของตัวเองอยู่แล้ว
    static bool CornerIsOpaque(string path, Sprite s)
    {
        string key = path + "#" + s.name;
        if (cornerCache.TryGetValue(key, out bool hit)) return hit;
        bool opaque = false;
        try
        {
            var tex = new Texture2D(2, 2);
            if (tex.LoadImage(File.ReadAllBytes(path)))
            {
                var r = s.rect;
                int x0 = (int)r.xMin + 1, y0 = (int)r.yMin + 1, x1 = (int)r.xMax - 2, y1 = (int)r.yMax - 2;
                int count = 0;
                foreach (var p in new[] { new Vector2Int(x0, y0), new Vector2Int(x1, y0), new Vector2Int(x0, y1), new Vector2Int(x1, y1) })
                    if (tex.GetPixel(p.x, p.y).a > 0.5f) count++;
                opaque = count >= 3;
            }
            Object.DestroyImmediate(tex);
        }
        catch { opaque = false; }
        cornerCache[key] = opaque;
        return opaque;
    }
}
