#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

// =====================================================================
// หลัง Build iOS: ใส่ข้อความขออนุญาตใช้ Bluetooth + ผูก CoreBluetooth ให้อัตโนมัติ
// (ถ้าไม่มีข้อความนี้ แอปจะปิดตัวทันทีตอนเริ่มใช้ Bluetooth)
// =====================================================================
public static class BreezIOSBuild
{
    [PostProcessBuild(100)]
    public static void OnPostBuild(BuildTarget target, string path)
    {
        if (target != BuildTarget.iOS) return;

        string plistPath = Path.Combine(path, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        var root = plist.root;
        root.SetString("NSBluetoothAlwaysUsageDescription", "Breez ใช้ Bluetooth เพื่อเชื่อมต่อเครื่องวัดลมหายใจ (Breath Gadget)");
        root.SetString("NSBluetoothPeripheralUsageDescription", "Breez ใช้ Bluetooth เพื่อเชื่อมต่อเครื่องวัดลมหายใจ (Breath Gadget)");
        plist.WriteToFile(plistPath);

        string projPath = PBXProject.GetPBXProjectPath(path);
        var proj = new PBXProject();
        proj.ReadFromFile(projPath);
        proj.AddFrameworkToProject(proj.GetUnityFrameworkTargetGuid(), "CoreBluetooth.framework", false);
        proj.AddFrameworkToProject(proj.GetUnityFrameworkTargetGuid(), "AVFoundation.framework", false);
        proj.WriteToFile(projPath);
    }
}
#endif
