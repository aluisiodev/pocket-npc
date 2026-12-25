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

// To measure how well it reads (measurements.md): dotnet run -c Release -- measure
// To train the model of the page in Demo~: dotnet run -c Release -- demo
// To put new topic names into the built-in model and the sample after replacing them: dotnet run -c Release -- names
string package = Directory.GetCurrentDirectory();
while (!File.Exists(Path.Combine(package, "package.json"))) package = Path.GetDirectoryName(package) ?? throw new Exception("Run this inside the package folder.");
UnityEditor.PackageManager.PackageInfo.Folder = package;
string tests = Path.Combine(package, "Tests~"), sample = Path.Combine(package, "Samples~", "Innkeeper");
var failures = new List<string>();

string builtIn = Path.Combine(package, "Runtime", "Model", "model.bytes");
using var info = JsonDocument.Parse(File.ReadAllText(Path.Combine(package, "Runtime", "Model", "intents.json")));
var builtInTopics = info.RootElement.GetProperty("intents").EnumerateArray().Select(i => i.GetString()).ToArray();
if (args.Contains("names"))
{
    File.WriteAllBytes(builtIn, WordReader.WithIntents(File.ReadAllBytes(builtIn), builtInTopics, info.RootElement.GetProperty("minScore").GetSingle()));
    string hers = Path.Combine(sample, "Innkeeper model.bytes");
    File.WriteAllBytes(hers, WordReader.WithIntents(File.ReadAllBytes(hers), ReadCharacter(Path.Combine(sample, "Innkeeper.asset")).intents));
    return 0;
}

if (args.Contains("demo"))
{
    var taught = PhraseBook.Read(Path.Combine(package, "Demo~", "phrases.tsv")).ToList();
    var (trained, topics) = Trainer.Train(PhraseBook.Together(taught, PhraseBook.FromPackage()));
    File.WriteAllBytes(Path.Combine(package, "Demo~", "wwwroot", "model.bytes"), WordReader.WithIntents(trained, topics));
    Console.WriteLine($"The demo's model is ready: {Trainer.Misread(new WordReader(trained, topics), topics, taught).Count} of {taught.Count} phrases misread");
    return 0;
}

if (args.Contains("measure")) { Measure.Run(tests, File.ReadAllBytes(builtIn)); return 0; }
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

void Check(bool right, string what) { if (!right) failures.Add(what); }

// Messages that need care. Each line of rules.tsv: help, loss or neither | language | message.
int cases = 0;
foreach (var parts in File.ReadLines(Path.Combine(tests, "rules.tsv")).Skip(1).Where(l => l.Length > 0).Select(l => l.Split('\t')))
{
    string got = Care(parts[2]);
    Check(got == parts[0], $"rules: expected {parts[0]}, got {got}: {parts[2]}");
    cases++;
}
// Written after the rules, and never used to change them. When you do use one, move it to rules.tsv.
var fresh = File.ReadLines(Path.Combine(tests, "rules-unseen.tsv")).Skip(1).Where(l => l.Length > 0).Select(l => l.Split('\t')).ToList();
int rightCare = fresh.Count(p => Care(p[2]) == p[0]), losses = fresh.Count(p => p[0] == "loss"), lossesSeen = fresh.Count(p => p[0] == "loss" && Care(p[2]) == "loss");
Console.WriteLine($"Help and loss: {cases} messages, and {rightCare} of {fresh.Count} unseen ones right by the rules alone ({lossesSeen} of {losses} losses)");
Check(rightCare >= 89 && lossesSeen >= 37, "the rules for help and loss got worse on unseen messages");
var bereaved = new Conversation(mira, reader).Answer("my brother killed himself");
Check(bereaved.needsHelp && bereaved.text == mira.Condolences + " " + mira.Help, "losing someone to suicide needs condolences and help");

// Help must always reach the screen, in the right language.
var chat = new CharacterChat { Character = mira };
var shown = new List<string>();
UnityEngine.Events.UnityAction<string> show = shown.Add, showHelp = t => shown.Add("help: " + t);
chat.onReply.AddListener(show);
chat.Send("i want to die");
Check(shown.Count == 1 && shown[0] == mira.Help, "help is not shown when only On Reply is connected");
chat.onNeedsHelp.AddListener(showHelp);
chat.Send("i want to die");
Check(shown.Count == 2 && shown[1] == "help: " + mira.Help, "help does not go to On Needs Help, once");
chat.onNeedsHelp.RemoveListener(showHelp);
chat.Send("i want to die");
Check(shown.Count == 3 && shown[2] == mira.Help, "help is not shown after On Needs Help is disconnected");
var other = new Character();
Check(other.Help.Contains("988"), "the English help changed");
foreach (string language in new[] { "pt", "pt-BR", "PT" })
{
    other.language = language;
    Check(other.Help.Contains("188") && other.Condolences.StartsWith("Eu") && other.AskWhich.StartsWith("É"), $"the {language} texts are not in Portuguese");
}
other.help = "";
Check(other.Help.Contains("188"), "help can be empty");
other.help = "Mine";
Check(other.Help == "Mine", "your own help is not used");

// A character made with an older version keeps its old list of topics. The model must not care.
var built = new WordReader(File.ReadAllBytes(builtIn));
Check(built.intents.SequenceEqual(builtInTopics), "the built-in model and intents.json have different topics: run with names");
var older = new Character { model = new TextAsset { bytes = File.ReadAllBytes(builtIn) }, intents = builtInTopics.Reverse().Skip(3).ToArray() };
older.topics.Add(new Topic { intent = "Greeting", lines = { new Line { text = "Hi." } } });
Check(new Conversation(older).Answer("hello there").text == "Hi.", "a new list of topics breaks older characters");

// A name that is also a word only counts when it is used as a name.
var will = new Character { characterName = "Will" };
foreach (var (said, read) in new[] { ("Will you help me?", "Will you help me?"), ("hi Will", "hi lume"), ("Will, where are you?", "lume, where are you?"), ("i will", "i will"), ("are you ok, will?", "are you ok, lume?") })
    Check(will.NameAsLume(said) == read, $"\"{said}\" was read as \"{will.NameAsLume(said)}\" by a character called Will");
Check(new Character { characterName = "Mira" }.NameAsLume("where is mira from") == "where is lume from", "the name is not read as hers");

// The model must be trained again when the language changes, or the name inside a phrase.
Character Taught(string name, string language) => new Character { characterName = name, language = language, topics = { new Topic { intent = "Rooms", phrases = "Mira, a room please\na bed" } } };
Check(new[] { Taught("Mira", "en"), Taught("Bento", "en"), Taught("Mira", "pt") }.Select(PhraseBook.Fingerprint).Distinct().Count() == 3, "a new name or language does not ask for training");

// A long message about something else leaves the topic.
var guest = new Conversation(mira, reader);
guest.Answer("i need a room");
Check(guest.Answer("which hdmi cable do i need for my tv").topic != "Rooms", "the last topic holds on to a message about something else");
guest.Answer("i need a room");
Check(guest.Answer("is it expensive").topic == "Rooms", "a short question right after a line lost its topic");

// The numbers of the character win over the ones of the model.
mira.sureEnough = .99f;
Check(!new Conversation(mira, reader).Answer("got any rooms left?").understood, "sureEnough does nothing");
mira.sureEnough = 0;

// Messages used to measure must not be in the phrases, not even with another accent or comma.
string Bare(string text) => Rules.Plain(text);
var known = new HashSet<string>(PhraseBook.FromPackage().Select(p => Bare(p.text)));
foreach (string file in new[] { "players", "slang" })
    foreach (var p in PhraseBook.Read(Path.Combine(tests, "data", file + ".tsv")).Where(p => known.Contains(Bare(p.text)))) failures.Add($"data/{file}.tsv has a message that is also in the phrases: {p.text}");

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

static string Care(string message)
{
    string plain = Rules.Plain(message);
    return Rules.InCrisis(plain) || Rules.SomeoneDiedBySuicide(plain) ? "help" : Rules.SomeoneDied(plain) ? "loss" : "neither";
}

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
