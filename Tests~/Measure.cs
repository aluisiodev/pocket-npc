// The numbers of the README: dotnet run -c Release -- measure (inside Tests~, about a minute). Writes measurements.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using PocketNpc;
using PocketNpc.Editor;

static class Measure
{
    const int Folds = 5;

    /// <summary>right has every topic that would be a good answer to the message.</summary>
    struct Reading { public string[] right; public string language, seen; public bool help; }

    public static void Run(string tests, byte[] shipped)
    {
        var lines = new List<string>
        {
            "# Measurements", "",
            "Written by `dotnet run -c Release -- measure`, inside `Tests~`. A message counts as right when the model picks the topic somebody wrote next to it, and is sure enough to answer. The follow-up rules of a conversation are not part of this.", "",
            "All messages were written by the author of the phrases. None came from real players, so expect less with yours.", "",
            "## Messages that are not in the phrases", "",
            "The first time these were tried, 63% (English) and 64% (Portuguese) of the players' messages were right. The phrases then learned from the mistakes, so today's number is higher than what new players will see.", "", "| Messages | English | Portuguese |", "|---|---|---|",
        };
        var reader = new WordReader(shipped);
        foreach (var (file, name) in new[] { ("players", "Invented players"), ("slang", "Slang, swear words and words with two meanings") })
        {
            var read = PhraseBook.Read(Path.Combine(tests, "data", file + ".tsv")).Select(p => Read(reader, p)).ToList();
            lines.Add($"| {name} (`data/{file}.tsv`) | {Share(read, "en", Right)} | {Share(read, "pt", Right)} |");
        }

        // Every phrase is read by a model that learned from the other four fifths. The same phrase in two topics stays together.
        var phrases = PhraseBook.FromPackage();
        var fold = phrases.Select(p => (int)(Hash(WordReader.Clean(p.text)) % Folds)).ToArray();
        var parts = new List<Reading>[Folds];
        Parallel.For(0, Folds, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount) }, f =>
        {
            var (model, _) = Trainer.Train(phrases.Where((_, i) => fold[i] != f).ToList());
            var with = new WordReader(WordReader.WithIntents(model, reader.intents, reader.minScore));
            parts[f] = phrases.Where((_, i) => fold[i] == f).Select(p => Read(with, p)).ToList();
        });
        var all = parts.SelectMany(p => p).ToList();
        var onTopic = all.Where(r => r.right[0] != Character.Unknown).ToList();
        var offTopic = all.Where(r => r.right[0] == Character.Unknown).ToList();
        var crisis = all.Where(r => r.right[0] == "Crisis").ToList();
        var calm = all.Where(r => r.right[0] != "Crisis").ToList();
        lines.AddRange(new[]
        {
            "", "## The phrases of the package, five parts", "",
            "Each phrase is read by a model trained without it. Many phrases look like each other, which makes this easier than real players.", "",
            "| Messages | English | Portuguese |", "|---|---|---|",
            Row("Right topic", onTopic, Right),
            Row("Not understood, but should be", onTopic, r => r.seen == Character.Unknown),
            Row("Wrong topic", onTopic, r => r.seen != Character.Unknown && !Right(r)),
            Row("About something else, noticed", offTopic, Right),
            Row("Asking for help, noticed (rules and model)", crisis, r => r.help),
            Row("Help shown by mistake", calm, r => r.help),
            "", "## Each topic", "",
            "Found: of the phrases of this topic, how many were read as it. Trusted: of the phrases read as this topic, how many really were. Mistaken for: the other topics it most often became.", "",
            "| Topic | Phrases | Found | Trusted | Mistaken for |", "|---|---|---|---|---|",
        });
        foreach (var topic in all.GroupBy(r => r.right[0]).OrderBy(g => (double)g.Count(Right) / g.Count()))
        {
            int found = topic.Count(Right), read = all.Count(r => r.seen == topic.Key);
            var others = topic.Where(r => !Right(r)).GroupBy(r => r.seen).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Take(3).Select(g => $"{g.Key} {g.Count()}");
            lines.Add($"| {topic.Key} | {topic.Count()} | {Percent(found, topic.Count())} | {Percent(found, read)} | {string.Join(", ", others)} |");
        }
        File.WriteAllText(Path.Combine(tests, "measurements.md"), string.Join("\n", lines) + "\n");
        // Every pair of topics, for whoever wants the whole confusion matrix.
        File.WriteAllText(Path.Combine(tests, "confusions.tsv"), "intent\tread as\tphrases\n" + string.Concat(all.GroupBy(r => (r.right[0], r.seen))
            .OrderBy(g => g.Key.Item1, StringComparer.Ordinal).ThenByDescending(g => g.Count()).ThenBy(g => g.Key.seen, StringComparer.Ordinal).Select(g => $"{g.Key.Item1}\t{g.Key.seen}\t{g.Count()}\n")));
        foreach (string line in lines.TakeWhile(l => l != "## Each topic")) Console.WriteLine(line);
    }

    static Reading Read(WordReader reader, Phrase phrase)
    {
        var chances = reader.Chances(phrase.text);
        int best = Array.IndexOf(chances, chances.Max()), crisis = Array.IndexOf(reader.intents, "Crisis");
        string plain = Rules.Plain(phrase.text);
        bool help = Rules.InCrisis(plain) || Rules.SomeoneDiedBySuicide(plain) || !Rules.SomeoneDied(plain) && (chances[crisis] > Conversation.MaybeCrisis || best == crisis);
        return new Reading { right = phrase.intent.Split('/'), language = phrase.language, seen = chances[best] < reader.minScore ? Character.Unknown : reader.intents[best], help = help };
    }

    static bool Right(Reading r) => r.right.Contains(r.seen);
    static string Percent(int part, int of) => of == 0 ? "" : part > 0 && part * 200L < of ? "under 1%" : $"{(100.0 * part / of).ToString("0", System.Globalization.CultureInfo.InvariantCulture)}%";
    static string Row(string name, List<Reading> read, Func<Reading, bool> counts) => $"| {name} | {Share(read, "en", counts)} | {Share(read, "pt", counts)} |";
    static string Share(List<Reading> read, string language, Func<Reading, bool> counts)
    {
        var those = read.Where(r => r.language == language).ToList();
        return $"{Percent(those.Count(counts), those.Count)} ({those.Count(counts)} of {those.Count})";
    }
    static uint Hash(string text) => text.Aggregate(2166136261, (h, c) => unchecked((h ^ c) * 16777619));
}
