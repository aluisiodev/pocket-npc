using System;
using System.IO;
using System.Linq;
using PocketNpc;
using PocketNpc.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>The window, the fields and the training. Needs graphics: run without -batchmode and without -quit.</summary>
public static class PocketNpcWindowCheck
{
    // -executeMethod PocketNpcWindowCheck.Window
    public static void Window()
    {
        Application.logMessageReceived += (text, stack, type) => { if (type != LogType.Log && type != LogType.Warning) File.AppendAllText("window-errors.txt", text + "\n" + stack + "\n"); };
        var mira = AssetDatabase.FindAssets("t:Character").Select(AssetDatabase.GUIDToAssetPath).Where(p => p.StartsWith("Assets/")).Select(AssetDatabase.LoadAssetAtPath<Character>).First();
        var data = new SerializedObject(mira);
        Debug.Log("CHECK fields sureEnough " + data.FindProperty("sureEnough").floatValue + " staysOnTopic " + data.FindProperty("staysOnTopic").floatValue + " (expected 0 and 3)");
        Debug.Log("CHECK needs training " + (PhraseBook.Fingerprint(mira) != mira.trainedOn) + " (expected False)");
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var trained = Trainer.Train(PhraseBook.Together(PhraseBook.Of(mira), PhraseBook.FromPackage()));
        Debug.Log("CHECK trained " + trained.intents.Length + " topics in " + watch.Elapsed.TotalSeconds.ToString("F1") + " s");
        Selection.activeObject = mira;
        Debug.Log("CHECK window " + EditorApplication.ExecuteMenuItem("Window/Pocket NPC"));
        double end = EditorApplication.timeSinceStartup + 15;
        EditorApplication.update += () =>
        {
            foreach (var w in Resources.FindObjectsOfTypeAll<EditorWindow>().Where(w => w.GetType().Namespace == "PocketNpc.Editor")) w.Repaint();
            if (EditorApplication.timeSinceStartup < end) return;
            Debug.Log("CHECK window closed, errors " + (File.Exists("window-errors.txt") ? "YES" : "none"));
            EditorApplication.Exit(0);
        };
    }
}
