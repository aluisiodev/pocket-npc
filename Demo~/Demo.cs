using System;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using PocketNpc;
using UnityEngine;

/// <summary>The bridge between the page and the package. Everything it calls is the same code that runs in Unity.</summary>
public static partial class Demo
{
    static string lines;
    static WordReader reader;
    static Character character;
    static Conversation talk;

    public static void Main() { }

    [JSExport]
    internal static void Load(byte[] model, string tsv)
    {
        reader = new WordReader(model);
        lines = tsv;
    }

    [JSExport]
    internal static void Start(string language)
    {
        character = new Character { characterName = "Pip", language = language, askWhich = "" };
        foreach (var topic in lines.Split('\n').Where(l => l.Length > 0).Select(l => l.Split('\t')).GroupBy(l => l[0]))
            character.topics.Add(new Topic
            {
                intent = topic.Key,
                lines = topic.Select(l => new Line { mood = l[1], text = l[language == "pt" ? 3 : 2], when = l.Length > 4 ? l[4] : "" }).ToList()
            });
        talk = new Conversation(character, reader);
    }

    /// <summary>What Pip says, and what the package understood.</summary>
    [JSExport]
    internal static string Answer(string message)
    {
        var reply = talk.Answer(message);
        var chances = reader.Chances(character.NameAsLume(message));
        var guesses = Enumerable.Range(0, chances.Length).OrderByDescending(i => chances[i]).Take(3);
        using var stream = new System.IO.MemoryStream();
        using (var json = new Utf8JsonWriter(stream))
        {
            json.WriteStartObject();
            json.WriteString("text", reply.text);
            json.WriteString("mood", reply.mood);
            json.WriteString("topic", reply.topic);
            json.WriteString("missing", reply.missingTopic);
            json.WriteNumber("chance", reply.chance);
            json.WriteBoolean("needsHelp", reply.needsHelp);
            json.WriteBoolean("understood", reply.understood);
            json.WriteStartArray("guesses");
            foreach (int i in guesses)
            {
                json.WriteStartObject();
                json.WriteString("topic", reader.intents[i]);
                json.WriteNumber("chance", chances[i]);
                json.WriteEndObject();
            }
            json.WriteEndArray();
            json.WriteEndObject();
        }
        return System.Text.Encoding.UTF8.GetString(stream.ToArray());
    }
}
