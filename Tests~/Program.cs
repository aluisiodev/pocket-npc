// Runs the package outside Unity: dotnet run -c Release (inside Tests~).
// 1. The Innkeeper sample must give the answers in talk.txt. 2. The trainer must learn her topics again from the phrases.
// To write talk.txt and Unity/expected.txt again after changing the lines or the model: dotnet run -c Release -- write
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
    // Every mood of the lines needs its picture, or the character disappears.
    string page = Path.Combine(tests, "..", "Demo~", "wwwroot");
    var faces = from who in new[] { "mira", "pip" }
                from line in File.ReadLines(Path.Combine(page, who + ".tsv"))
                select who + "-" + (line.Split('\t')[1] is { Length: > 0 } mood ? mood : "normal") + ".png";
    var missing = faces.Distinct().Where(face => !File.Exists(Path.Combine(page, face))).ToList();
    if (missing.Count > 0) { Console.WriteLine("Missing pictures: " + string.Join(", ", missing)); return 1; }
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
if (args.Contains("write"))
{
    File.WriteAllText(Path.Combine(tests, "talk.txt"), string.Join("\n", written) + "\n");
    // What the checks inside Unity must give.
    var inUnity = new List<string>();
    talk = new Conversation(mira, reader);
    foreach (string line in File.ReadAllLines(Path.Combine(tests, "Unity", "talk.txt")))
    {
        if (line == "---") { talk = new Conversation(mira, reader); inUnity.Add(line); continue; }
        var r = talk.Answer(line);
        inUnity.Add(string.Join(" | ", line, r.topic, r.chance.ToString("F3", CultureInfo.InvariantCulture), r.mood, "help=" + r.needsHelp, "events=1", r.text));
    }
    File.WriteAllText(Path.Combine(tests, "Unity", "expected.txt"), string.Join("\n", inUnity) + "\n");
    return 0;
}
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

// Follow-ups: a word, a kind of question in two languages, "not", and the lines for any last line.
var keeper = new Character { model = mira.model, intents = mira.intents, topics =
{
    new Topic { intent = "Greeting", lines = { new Line { text = "Hi. Mind the zipper, I live here.", followUps =
    {
        new FollowUp { when = "zipper, zíper", text = "It sticks." }, new FollowUp { when = "why?", text = "It's free." }, new FollowUp { when = "how much?", text = "Three months." }
    } } } },
    new Topic { intent = "Rooms", lines = { new Line { text = "One room left." }, new Line { text = "Then the bench is free.", when = "not" } } },
    new Topic { intent = Character.LastLine, lines = { new Line { text = "Ask my mother.", when = "why?" }, new Line { text = "Really.", when = "really?" }, new Line { text = "You see?" } } },
    new Topic { intent = Character.Unknown, lines = { new Line { text = "What?" } } }
} };
void Says(string what, params string[] messagesAndAnswers)
{
    var with = new Conversation(keeper, reader);
    for (int i = 0; i < messagesAndAnswers.Length; i += 2)
    {
        string got = with.Answer(messagesAndAnswers[i]).text;
        Check(got == messagesAndAnswers[i + 1], $"{what}: \"{messagesAndAnswers[i]}\" got \"{got}\"");
    }
}
Says("a word of the last line", "hi", "Hi. Mind the zipper, I live here.", "a zipper?", "It sticks.", "why?", "It's free.", "why?", "Ask my mother.");
Says("a kind of question, in Portuguese", "oi", "Hi. Mind the zipper, I live here.", "por quê?", "It's free.", "há quanto tempo?", "Three months.", "sério?", "Really.");
Says("the last question of a message", "hi", "Hi. Mind the zipper, I live here.", "haha nice. do you have a room?", "One room left.");
Says("turning it down", "i dont want a room", "Then the bench is free.");

// People and things the character knows, and the questions it asks back.
Line Asked(string text, params string[] whenAndText) => new Line { text = text, followUps = Enumerable.Range(0, whenAndText.Length / 2).Select(i => new FollowUp { when = whenAndText[2 * i], text = whenAndText[2 * i + 1] }).ToList() };
void Talks(string what, Character who, params string[] messagesAndAnswers) { var before = keeper; keeper = who; Says(what, messagesAndAnswers); keeper = before; }
Character Knowing(params Line[] asks) => new Character { characterName = "Mira", model = mira.model, intents = mira.intents, topics =
{
    new Topic { intent = "Greeting", lines = { new Line { text = "Hi." } } },
    new Topic { intent = Character.Knows, lines =
    {
        new Line { text = "Flour up to the eyebrows.", when = "baker/bread + who?/what?" }, new Line { text = "Two doors down.", when = "baker/bread + where?" }, new Line { text = "That one.", when = "baker" },
        new Line { text = "In the mountain.", when = "dragon + where?" }, new Line { text = "Upstairs, next to mine.", when = "room/bed + where?/live/sleep" },
    } },
    new Topic { intent = Character.LastLine, lines = { new Line { text = "I'm calm.", when = "don't worry..." }, new Line { text = "It's written.", when = "it's a deal..." }, new Line { text = "I asked the cat.", when = "why?" }, new Line { text = "Who knows.", when = "is it?" } } },
    new Topic { intent = Character.Asks, lines = asks.ToList() },
    new Topic { intent = Character.Unknown, lines = { new Line { text = "What?" } } }
} };
Talks("the right one of what it knows", Knowing(), "who is the baker?", "Flour up to the eyebrows.", "where is he?", "Two doors down.");
Talks("another subject in the question", Knowing(), "where does the dragon sleep?", "In the mountain.");
Talks("a word alone", Knowing(), "the baker, huh", "That one.");
Character Asking() => Knowing(Asked("Do you snore?", "yes/sim/sometimes", "Then the end of the corridor.", "no/not", "Everybody says no.", "*", "The wall will tell me.", "back?", "Me? Never.", "why?", "For the room."));
Talks("an answer to its question", Asking(), "hi", "Hi. Do you snore?", "no, never", "Everybody says no.");
Talks("any other answer", Asking(), "hi", "Hi. Do you snore?", "my wife left a note about it", "The wall will tell me.");
Talks("an answer that is no answer", Asking(), "hi", "Hi. Do you snore?", "not sure", "The wall will tell me.");
Talks("yes, in Portuguese", Asking(), "hi", "Hi. Do you snore?", "acho que às vezes sim", "Then the end of the corridor.");
Talks("the question turned back", Asking(), "hi", "Hi. Do you snore?", "and you?", "Me? Never.");
Talks("why it asks", Asking(), "hi", "Hi. Do you snore?", "yeah, why do you ask?", "For the room.");
Talks("an answer and a question", Asking(), "hi", "Hi. Do you snore?", "sometimes. who is the baker?", "Then the end of the corridor. Flour up to the eyebrows.");
Talks("a remark about what it said, not an answer", Asking(), "hi", "Hi. Do you snore?", "relax!", "I'm calm.");
Talks("a yes with a no after it", Asking(), "hi", "Hi. Do you snore?", "yes. don't tell anyone", "Then the end of the corridor.");
Talks("a no after a but", Asking(), "hi", "Hi. Do you snore?", "my wife does, but not me", "The wall will tell me.");
Talks("no way", Asking(), "hi", "Hi. Do you snore?", "no way", "Everybody says no.");
Talks("an answer and something it knows", Asking(), "hi", "Hi. Do you snore?", "sometimes. I never sleep in a cold room", "Then the end of the corridor. Upstairs, next to mine.");
Character InPortuguese() { var c = Asking(); c.language = "pt"; return c; }
Talks("the Portuguese no", InPortuguese(), "oi", "Hi. Do you snore?", "ronco no inverno", "The wall will tell me.");
foreach (string plain in new[] { "quero", "eu quero", "i want to", "não quero" })
{
    Check(!new Conversation(Asking(), reader).Answer(plain).needsHelp, $"\"{plain}\" is not a cry for help");
    var deadly = new Conversation(new Character { characterName = "Mira", topics = { new Topic { intent = "Greeting", lines = { new Line { text = "Do you want to die up there?" } } } } }, reader);
    deadly.Answer("hi");
    if (plain == "i want to") Check(deadly.Answer(plain).needsHelp, "\"I want to\" after a line about dying needs help");
}
Check(Rules.Simply("there is a candle, does that count?", true) == "there is a candle" && Rules.Simply("what if I told you I am a king", false) == "I am a king", "the words around a message are kept");
Check(Rules.IsUnsure("nao sei") && !Rules.IsUnsure("nao") && Rules.SaysNo("nunca lembro") && !Rules.SaysNo("not sure") && !Rules.SaysNo("sim"), "\"no\" and \"I don't know\" are read wrong");
Check(Rules.SameWord("barrels", "barrel") && Rules.SameWord("dragon", "draogn") && !Rules.SameWord("cadeira", "cadeia") && !Rules.SameWord("barato", "barata"), "words are matched wrong");
Check(new Character { characterName = "Mira" }.WithoutName("hey Mira, how much is a room?") == "how much is a room?" && new Character { characterName = "Mira" }.WithoutName("hi Mira") == null, "the name is not taken out");
Check(new Conversation(older).Answer("why?").topic == Character.Unknown, "a character without follow-ups answers one");
Check(Rules.Sentences("Hi! Four coins? That's a lot, but ok").SequenceEqual(new[] { "Hi!", "Four coins?", "That's a lot", "but ok" }), "a message is split wrong");
Check(Rules.WithoutNotWanting("I don't want a room") == "I want a room" && Rules.WithoutNotWanting("não quero quarto") == "quero quarto" && Rules.WithoutNotWanting("a room") == null, "\"not\" is read wrong");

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
            case "- when": said.followUps.Add(new FollowUp { when = value }); break;
            case "- text": topic.lines.Add(new Line { text = value }); break;
            case "when": said.when = value; break;
            case "text": said.followUps.Last().text = value; break;
            case "mood": if (said.followUps.Count > 0) said.followUps.Last().mood = value; else said.mood = value; break;
            case "ifYes": said.ifYes = value; break;
            case "ifNo": said.ifNo = value; break;
            case "ifWhy": said.ifWhy = value; break;
        }
    }
    character.intents = names.ToArray();
    return character;
}
