using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class SakuraMobileComfortChecks
{
    static SakuraMobileComfortChecks() { EditorApplication.delayCall += Run; }
    [MenuItem("Tools/Sakura/Check Mobile Comfort")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        int checks = 0;
        Action<bool, string> check = (ok, label) => { if (!ok) throw new Exception(label); checks++; };
        foreach (float pivot in new[] { 0f, .5f, 1f })
        {
            var rect = new Rect(-260 * pivot, 0, 260, 260);
            check(MobileController.HorizontalInput(rect.center.x, rect, 70) == 0, "Neutral centre");
            check(MobileController.HorizontalInput(rect.center.x - 70, rect, 70) == -1, "Full left inside pad");
            check(MobileController.HorizontalInput(rect.center.x + 70, rect, 70) == 1, "Full right inside pad");
            check(Mathf.Abs(MobileController.HorizontalInput(rect.center.x - 35, rect, 70)
                + MobileController.HorizontalInput(rect.center.x + 35, rect, 70)) < .001f, "Symmetric travel");
        }
        var remote = SafeArea.ComfortableArea(new Rect(0, 0, 2400, 1080), 2400, 1080);
        check(remote.xMin >= 150 && remote.xMax <= 2250, "Remote landscape thumb margins");
        var hardware = SafeArea.ComfortableArea(new Rect(180, 40, 2040, 1040), 2400, 1080);
        check(hardware.xMin >= 180 && hardware.xMax <= 2220 && hardware.yMin >= 40, "Hardware safe area preserved");
        var portrait = SafeArea.ComfortableArea(new Rect(0, 0, 1080, 2400), 1080, 2400);
        check(portrait.width > 0 && portrait.height > 0, "Portrait bounds valid");
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/MobileComfort-checks.txt", "PASS: " + checks + " joystick and safe-area checks. Physical phone comfort still needs user verification.");
        Debug.Log("Mobile comfort: " + checks + " checks passed.");
    }
}
