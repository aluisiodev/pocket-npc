using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using PocketNpc;
using UnityEngine;

/// <summary>In a build started with -talk in.txt out.txt: opens the sample scene, sends every line and writes the answers.</summary>
public static class TalkTest
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Run()
    {
        var args = System.Environment.GetCommandLineArgs();
        int at = System.Array.IndexOf(args, "-talk");
        if (at < 0 || Application.isEditor) return;
        try
        {
            var chat = (CharacterChat)Object.FindObjectOfType(typeof(CharacterChat));
            var said = new List<string>();
            chat.onReply.AddListener(said.Add); chat.onNeedsHelp.AddListener(said.Add);
            File.WriteAllText(args[at + 2], Talk(chat, said, File.ReadAllLines(args[at + 1])));
        }
        catch (System.Exception e) { File.WriteAllText(args[at + 2], "FAILED " + e); }
        Application.Quit();
    }

    public static string Talk(CharacterChat chat, List<string> said, string[] messages)
    {
        var all = new StringBuilder();
        foreach (var message in messages)
        {
            if (message == "---") { chat.Character = chat.Character; all.Append("---\n"); continue; }
            said.Clear(); chat.Send(message);
            var r = chat.LastReply;
            all.Append(message + " | " + r.topic + " | " + r.chance.ToString("F3", CultureInfo.InvariantCulture) + " | " + r.mood + " | help=" + r.needsHelp + " | events=" + said.Count + " | " + r.text + "\n");
        }
        return all.ToString();
    }
}
