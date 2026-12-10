using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

// Input System 1.20.1 looks for GenericRemote in EditorApplication's assembly.
// Unity 6.6 keeps that API in UnityEditor.GenericRemoteModule instead.
// Register the package's own parser only when its assembly lookup cannot work.
// Editor-only: does not change touch handling in Android/iOS builds.
[InitializeOnLoad]
public static class SakuraRemoteCompatibility
{
    static Func<IntPtr, bool> handler;
    static MethodInfo remove;
    static SakuraRemoteCompatibility()
    {
        EditorApplication.delayCall += Register;
        AssemblyReloadEvents.beforeAssemblyReload += Unregister;
        EditorApplication.quitting += Unregister;
    }
    static void Register()
    {
        const string remoteName = "UnityEditor.Remote.GenericRemote";
        if (typeof(EditorApplication).Assembly.GetType(remoteName) != null) return;
        var assemblies = AppDomain.CurrentDomain.GetAssemblies();
        var remote = assemblies.Select(a => a.GetType(remoteName)).FirstOrDefault(t => t != null);
        var support = assemblies.Select(a => a.GetType("UnityEngine.InputSystem.UnityRemoteSupport")).FirstOrDefault(t => t != null);
        var parser = support?.GetMethod("ProcessMessageFromUnityRemote", BindingFlags.NonPublic | BindingFlags.Static);
        var add = remote?.GetMethod("AddMessageHandler", BindingFlags.Public | BindingFlags.Static);
        remove = remote?.GetMethod("RemoveMessageHandler", BindingFlags.Public | BindingFlags.Static);
        if (parser == null || add == null || remove == null)
        {
            Debug.LogWarning("Sakura Remote: compatibility APIs unavailable; no input settings were changed.");
            return;
        }
        handler = (Func<IntPtr, bool>)Delegate.CreateDelegate(typeof(Func<IntPtr, bool>), parser);
        add.Invoke(null, new object[] { handler });
        Debug.Log("Sakura Remote: registered Input System touch parser through " + remote.Assembly.GetName().Name
            + "; original lookup was " + typeof(EditorApplication).Assembly.GetName().Name);
    }
    static void Unregister()
    {
        if (handler == null) return;
        remove?.Invoke(null, new object[] { handler });
        handler = null;
    }
}
