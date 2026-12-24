using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PocketNpc.Editor
{
    /// <summary>The phrases that come with the package and the ones you wrote for a character.</summary>
    public static class PhraseBook
    {
        public struct BuiltIn { public string group, intent, description; }

        static string Folder
        {
            get
            {
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(WordReader).Assembly);
                return Path.Combine(package == null ? "Packages/com.aluisiodev.pocket-npc" : package.resolvedPath, "Phrases~");
            }
        }

        /// <summary>The topics that need no phrases of yours.</summary>
        public static List<BuiltIn> BuiltIns() => File.ReadAllLines(Path.Combine(Folder, "intents.txt")).Select(l => l.Split('|')).Where(p => p.Length == 3)
            .Select(p => new BuiltIn { group = p[0], intent = p[1], description = p[2] }).ToList();

        /// <summary>The phrases of a character, one per line of each topic.</summary>
        public static List<Phrase> Of(Character character) => character.topics.Where(t => !string.IsNullOrWhiteSpace(t.intent) && !string.IsNullOrWhiteSpace(t.phrases))
            .SelectMany(t => t.phrases.Split('\n').Select(p => p.Trim()).Where(p => p.Length > 0).Select(p => new Phrase { intent = t.intent.Trim(), language = character.language, text = p })).ToList();

        public static List<Phrase> FromPackage() => Read(Path.Combine(Folder, "off_topic.tsv")).Concat(Read(Path.Combine(Folder, "topics.tsv"))).ToList();

        public static IEnumerable<Phrase> Read(string path) => File.ReadAllLines(path).Skip(1).Select(l => l.Split('\t')).Where(p => p.Length >= 3)
            .Select(p => new Phrase { intent = p[0], language = p[1], text = p[2] });

        /// <summary>Yours win: when you teach a phrase the package already has, the package's own is left out. Only phrases about hurting oneself always stay.</summary>
        public static List<Phrase> Together(IEnumerable<Phrase> yours, IEnumerable<Phrase> fromPackage)
        {
            var seen = new HashSet<string>();
            return yours.Where(p => seen.Add(WordReader.Clean(p.text))).ToList()
                .Concat(fromPackage.Where(p => seen.Add(WordReader.Clean(p.text)) || p.intent == "Crisis")).ToList();
        }

        /// <summary>Changes when something the model learns changes: the phrases, their language or the name inside them. Empty when it needs no training.</summary>
        public static string Fingerprint(Character character)
        {
            uint h = 2166136261;
            var yours = Of(character);
            foreach (var p in yours) foreach (char c in p.intent + "\t" + character.NameAsLume(p.text) + "\n") h = unchecked((h ^ c) * 16777619);
            string language = (character.language ?? "").Trim().ToLowerInvariant();
            return yours.Count == 0 ? "" : yours.Count + "-" + h.ToString("x8") + (language == "en" ? "" : "-" + language); // characters in English keep the one they have
        }
    }
}
