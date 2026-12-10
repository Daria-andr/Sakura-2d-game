using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;

[InitializeOnLoad]
public static class SakuraRemoteDiagnostics
{
    static double next;
    static SakuraRemoteDiagnostics() { EditorApplication.update += Report; }
    static void Report()
    {
        if (EditorApplication.timeSinceStartup < next) return;
        next = EditorApplication.timeSinceStartup + 3;
        var b = new StringBuilder();
        b.AppendLine("Play=" + EditorApplication.isPlaying + " Focus=" + Application.isFocused + " timeScale=" + Time.timeScale);
        b.AppendLine("Input=" + InputSystem.settings.editorInputBehaviorInPlayMode + " Background=" + InputSystem.settings.backgroundBehavior);
        foreach (var d in InputSystem.devices) b.AppendLine("Device=" + d.name + " remote=" + d.remote + " enabled=" + d.enabled);
        var es = EventSystem.current;
        b.AppendLine("UI=" + (es ? es.currentInputModule?.GetType().Name : "none"));
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var type = assembly.GetType("UnityEditor.Remote.GenericRemote");
            if (type != null) {
                b.AppendLine("Remote API assembly=" + assembly.GetName().Name);
                foreach (var m in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)) b.AppendLine(m.ToString() + " public=" + m.IsPublic);
            }
            var support = assembly.GetType("UnityEngine.InputSystem.UnityRemoteSupport");
            if (support != null) b.AppendLine("Input bridge connected=" + support.GetProperty("isConnected", BindingFlags.Public | BindingFlags.Static)?.GetValue(null));
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/Remote-input-diagnostics.txt", b.ToString());
    }
}
