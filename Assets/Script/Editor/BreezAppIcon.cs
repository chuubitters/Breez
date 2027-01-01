using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// ตั้งไอคอนแอปให้อัตโนมัติ 1 ครั้ง (เฉพาะตอนที่ยังไม่ได้ตั้ง Default Icon เอง)
[InitializeOnLoad]
public static class BreezAppIcon
{
    const string Path = "Assets/element/UI/breez_app_icon.png";

    static BreezAppIcon() => EditorApplication.delayCall += Apply;

    static void Apply()
    {
        foreach (var t in PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any)) if (t != null) return;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
        if (icon == null) return;
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        AssetDatabase.SaveAssets();
        Debug.Log("[Breez] ตั้งไอคอนแอปแล้ว");
    }
}
