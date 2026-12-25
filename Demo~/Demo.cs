using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using PocketNpc;
using UnityEngine;

/// <summary>The bridge between the page and the package. Everything it calls is the same code that runs in Unity.</summary>
public static partial class Demo
{
    static readonly Dictionary<string, Character> characters = new Dictionary<string, Character>();
    static readonly Dictionary<string, Conversation> talks = new Dictionary<string, Conversation>();
    static WordReader reader; // both characters share one model

    public static void Main() { }

    [JSExport]
    internal static void Load(byte[] model) => reader = new WordReader(model);

    /// <summary>A new conversation. lines: topic, mood, English, Portuguese and the words that call the line.</summary>
    [JSExport]
    internal static void Start(string name, string language, string lines)
    {
        var character = characters[name] = new Character { characterName = name, language = language, askWhich = "" };
        foreach (var topic in lines.Split('\n').Where(l => l.Length > 0).Select(l => l.Split('\t')).GroupBy(l => l[0]))
            character.topics.Add(new Topic
            {
                intent = topic.Key,
                lines = topic.Select(l => new Line { mood = l[1], text = l[language == "pt" ? 3 : 2], when = l.Length > 4 ? l[4] : "" }).ToList()
            });
        talks[name] = new Conversation(character, reader);
    }

    /// <summary>What the character says, and what the package understood.</summary>
    [JSExport]
    internal static string Answer(string name, string message)
    {
        var reply = talks[name].Answer(message);
        var chances = reader.Chances(characters[name].NameAsLume(message));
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
