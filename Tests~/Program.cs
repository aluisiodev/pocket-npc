// Runs the package outside Unity: dotnet run -c Release (inside Tests~).
// 1. The Innkeeper sample must give the answers in talk.txt. 2. The trainer must learn her topics again from the phrases.
// To write talk.txt again after changing the lines or the model: dotnet run -c Release -- write
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using PocketNpc;
using PocketNpc.Editor;
using UnityEngine;

string package = Directory.GetCurrentDirectory();
while (!File.Exists(Path.Combine(package, "package.json"))) package = Path.GetDirectoryName(package) ?? throw new Exception("Run this inside the package folder.");
UnityEditor.PackageManager.PackageInfo.Folder = package;
string tests = Path.Combine(package, "Tests~"), sample = Path.Combine(package, "Samples~", "Innkeeper");
var failures = new List<string>();

var mira = ReadCharacter(Path.Combine(sample, "Innkeeper.asset"));
mira.model = new TextAsset { bytes = File.ReadAllBytes(Path.Combine(sample, "Innkeeper model.bytes")) };

// Each line of talk.txt: message | topic | chance | answer. "---" starts a new conversation.
var expected = File.ReadAllLines(Path.Combine(tests, "talk.txt"));
var written = new List<string>();
var reader = mira.CreateReader();
var talk = new Conversation(mira, reader);
foreach (string line in expected)
{
    if (line == "---") { talk = new Conversation(mira, reader); written.Add(line); continue; }
    var parts = line.Split(" | ");
    var reply = talk.Answer(parts[0]);
    written.Add(string.Join(" | ", parts[0], reply.topic, reply.chance.ToString("F3", CultureInfo.InvariantCulture), reply.text));
    if (args.Contains("write")) continue;
    if (reply.topic != parts[1] || reply.text != parts[3] || Math.Abs(reply.chance - float.Parse(parts[2], CultureInfo.InvariantCulture)) > .002f)
        failures.Add($"expected {line}\n     got {written.Last()}");
}
if (args.Contains("write")) { File.WriteAllText(Path.Combine(tests, "talk.txt"), string.Join("\n", written) + "\n"); return 0; }
Console.WriteLine($"Conversation: {written.Count(l => l != "---")} messages, {failures.Count} wrong");

// Phrases she was never taught, one per line: topic, phrase.
var unseen = PhraseBook.Read(Path.Combine(tests, "unseen.tsv")).ToList();
var yours = PhraseBook.Of(mira);
var watch = System.Diagnostics.Stopwatch.StartNew();
var (model, intents) = Trainer.Train(PhraseBook.Together(yours.Select(p => new Phrase { intent = p.intent, language = p.language, text = p.text }), PhraseBook.FromPackage()));
double seconds = watch.Elapsed.TotalSeconds;
int misread = Trainer.Misread(new WordReader(model, intents), intents, yours).Count, right = Right(model, intents), shipped = Right(mira.model.bytes, mira.intents);
Console.WriteLine($"Training: {seconds:F1} s, {intents.Length} topics, {misread} of her {yours.Count} phrases misread, {right} of {unseen.Count} unseen phrases right (the shipped model: {shipped})");
if (misread > 3) failures.Add($"{misread} of her own phrases are misread after training");
if (right < shipped - 2) failures.Add($"only {right} unseen phrases right after training");
if (PhraseBook.Fingerprint(mira) != mira.trainedOn) failures.Add("The sample was not trained again after its phrases changed");

foreach (string failure in failures) Console.WriteLine("FAILED " + failure);
Console.WriteLine($"{System.Runtime.InteropServices.RuntimeInformation.OSDescription}, {System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture}: {(failures.Count == 0 ? "all good" : "failed")}");
return failures.Count == 0 ? 0 : 1;

int Right(byte[] bytes, string[] names)
{
    var with = new WordReader(bytes, names);
    return unseen.Count(p => { var chances = with.Chances(p.text); return names[Array.IndexOf(chances, chances.Max())] == p.intent; });
}

// Only what the sample's file has: one "key: value" per line, with the text between quotes.
static Character ReadCharacter(string path)
{
    var character = ScriptableObject.CreateInstance<Character>();
    character.name = "Innkeeper";
    var names = new List<string>();
    bool inNames = false;
    foreach (string raw in File.ReadAllLines(path))
    {
        string line = raw.Trim();
        if (inNames && line.StartsWith("- ")) { names.Add(line.Substring(2)); continue; }
        inNames = line == "intents:";
        int colon = line.IndexOf(": ", StringComparison.Ordinal);
        if (colon < 0) continue;
        string key = line.Substring(0, colon), value = line.Substring(colon + 2);
        if (value.StartsWith("\"")) value = JsonSerializer.Deserialize<string>(value);
        var topic = character.topics.LastOrDefault();
        var said = topic?.lines.LastOrDefault();
        switch (key)
        {
            case "characterName": character.characterName = value; break;
            case "language": character.language = value; break;
            case "askWhich": character.askWhich = value; break;
            case "condolences": character.condolences = value; break;
            case "help": character.help = value; break;
            case "trainedOn": character.trainedOn = value; break;
            case "minScore": character.minScore = float.Parse(value, CultureInfo.InvariantCulture); break;
            case "- intent": character.topics.Add(new Topic { intent = value }); break;
            case "about": topic.about = value; break;
            case "phrases": topic.phrases = value; break;
            case "- text": topic.lines.Add(new Line { text = value }); break;
            case "when": said.when = value; break;
            case "mood": said.mood = value; break;
            case "ifYes": said.ifYes = value; break;
            case "ifNo": said.ifNo = value; break;
            case "ifWhy": said.ifWhy = value; break;
        }
    }
    character.intents = names.ToArray();
    return character;
}
