// Just enough of Unity to run the package's own code in a console, without Unity.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object { public string name = ""; }
    public static class Debug { public static void LogError(object message, Object about = null) => Console.WriteLine(message); }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : new() => new T(); }
    public class MonoBehaviour : Object { }
    public class TextAsset : Object { public byte[] bytes; public string text; }
    public class SerializeField : Attribute { }
    public class HideInInspector : Attribute { }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    public class TextAreaAttribute : Attribute { public TextAreaAttribute(int min, int max) { } }
    public class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; }
    public class AddComponentMenu : Attribute { public AddComponentMenu(string path) { } }
}

namespace UnityEngine.Events
{
    public enum UnityEventCallState { Off, EditorAndRuntime, RuntimeOnly }
    public delegate void UnityAction<T>(T value);

    public class UnityEvent<T>
    {
        readonly List<UnityAction<T>> listeners = new List<UnityAction<T>>();
        public void AddListener(UnityAction<T> listener) => listeners.Add(listener);
        public void RemoveListener(UnityAction<T> listener) => listeners.RemoveAll(l => l == listener);
        public void RemoveAllListeners() => listeners.Clear();
        public int GetPersistentEventCount() => 0; // what the Inspector connects
        public UnityEngine.Object GetPersistentTarget(int index) => null;
        public UnityEventCallState GetPersistentListenerState(int index) => UnityEventCallState.RuntimeOnly;
        public string GetPersistentMethodName(int index) => "";
        public void Invoke(T value) { foreach (var listener in listeners) listener(value); }
    }
}

namespace UnityEditor.PackageManager
{
    public class PackageInfo
    {
        public static string Folder;
        public string resolvedPath;
        public static PackageInfo FindForAssembly(System.Reflection.Assembly assembly) => new PackageInfo { resolvedPath = Folder };
    }
}
