// Just enough of Unity to run the package's own code in a console, without Unity.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object { public string name = ""; }
    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : new() => new T(); }
    public class MonoBehaviour : Object { }
    public class TextAsset : Object { public byte[] bytes; public string text; }
    public class SerializeField : Attribute { }
    public class HideInInspector : Attribute { }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    public class TextAreaAttribute : Attribute { public TextAreaAttribute(int min, int max) { } }
    public class CreateAssetMenuAttribute : Attribute { public string fileName, menuName; }
    public class AddComponentMenu : Attribute { public AddComponentMenu(string path) { } }
}

namespace UnityEngine.Events
{
    public class UnityEvent<T>
    {
        readonly List<Action<T>> listeners = new List<Action<T>>();
        public void AddListener(Action<T> listener) => listeners.Add(listener);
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
