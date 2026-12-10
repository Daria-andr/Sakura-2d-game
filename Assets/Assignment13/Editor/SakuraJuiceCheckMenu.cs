using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class SakuraJuiceCheckMenu
{
    static SakuraJuiceCheckMenu() { EditorApplication.playModeStateChanged += Changed; }
    [MenuItem("Tools/Sakura/Assignment 13/Run Play Mode Checks")]
    public static void Run()
    {
        if (EditorApplication.isPlaying) return;
        SessionState.SetBool("SakuraJuiceChecks", true);
        EditorApplication.isPlaying = true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("SakuraJuiceChecks", false)) return;
        SessionState.SetBool("SakuraJuiceChecks", false);
        new GameObject("Juice checks - isolated save").AddComponent<SakuraJuiceChecks>();
    }
}
