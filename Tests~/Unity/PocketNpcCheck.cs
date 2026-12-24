using System.Collections.Generic;
using System.IO;
using System.Linq;
using PocketNpc;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PocketNpcCheck
{
    const string Id = "com.aluisiodev.pocket-npc";

    // 1. -executeMethod PocketNpcCheck.ImportSample
    public static void ImportSample()
    {
        var info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/" + Id + "/package.json");
        Debug.Log("CHECK package " + info.version + " source " + info.source + " at " + info.resolvedPath);
        foreach (var s in Sample.FindByPackage(Id, info.version)) Debug.Log("CHECK sample " + s.displayName + " imported " + s.Import(Sample.ImportOptions.OverridePreviousImports));
        AssetDatabase.Refresh();
    }

    static string ScenePath() => AssetDatabase.FindAssets("Innkeeper t:Scene").Select(AssetDatabase.GUIDToAssetPath).First(p => p.StartsWith("Assets/"));

    // 2. -executeMethod PocketNpcCheck.TalkInEditor   (reads talk.txt, writes editor.txt, both in the project folder)
    public static void TalkInEditor()
    {
        EditorSceneManager.OpenScene(ScenePath());
        var chat = (CharacterChat)Object.FindObjectOfType(typeof(CharacterChat));
        var said = new List<string>();
        chat.onReply.AddListener(said.Add); chat.onNeedsHelp.AddListener(said.Add);
        File.WriteAllText("editor.txt", TalkTest.Talk(chat, said, File.ReadAllLines("talk.txt")));
        Debug.Log("CHECK talk done");
    }

    // 3. -executeMethod PocketNpcCheck.BuildIl2cpp   or   PocketNpcCheck.BuildMono
    public static void BuildIl2cpp() => Build(ScriptingImplementation.IL2CPP, "Il2cpp");
    public static void BuildMono() => Build(ScriptingImplementation.Mono2x, "Mono");
    static void Build(ScriptingImplementation backend, string name)
    {
#pragma warning disable 618
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, backend);
#pragma warning restore 618
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath() }, "Builds/" + name + "/Innkeeper.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("CHECK build " + name + " " + report.summary.result + " errors " + report.summary.totalErrors + " time " + report.summary.totalTime);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
