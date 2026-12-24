using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PocketNpc
{
    public struct Reply
    {
        public string text;
        /// <summary>The mood you gave the line. Empty when it has none.</summary>
        public string mood;
        /// <summary>What the message was about, or Character.Unknown.</summary>
        public string topic;
        /// <summary>How sure the model was, from 0 to 1. It is 1 when a rule decided.</summary>
        public float chance;
        /// <summary>The player may be in danger. The text says where to find help: show it plainly, without effects or jokes.</summary>
        public bool needsHelp;
        /// <summary>False when the character did not understand. Good messages to teach.</summary>
        public bool understood;
        /// <summary>The topic of the message, when the character has no lines about it.</summary>
        public string missingTopic;
    }

    /// <summary>
    /// One player talking to one character. Remembers the last line, so "yes", "no" and "why" make sense,
    /// and does not repeat a line until its topic runs out.
    /// </summary>
    public sealed class Conversation
    {
        internal const double MaybeCrisis = 0.25;   // offering help by mistake is better than joking by mistake
        const double AskWhichTopic = 0.08; // a guess this weak becomes "is it about {a} or {b}?"
        const double RareWord = 8.5;       // only a word this rare is worth giving back

        /// <summary>These come and go in one message, so the next one is not more likely to be about them.</summary>
        static readonly string[] QuickTopics = { Character.Unknown, "Greeting", "Goodbye", "Crisis", "Thanks", "Testing", "Agree", "Refuse", "Reaction", "Swear" };
        static readonly Regex Letters = new Regex(@"[^\W\d_]+(?:'[^\W\d_]+)*", RegexOptions.CultureInvariant);

        readonly Character character;
        readonly WordReader reader;
        readonly HashSet<Line> said = new HashSet<Line>();
        readonly Dictionary<Line, Dictionary<int, double>> vectors = new Dictionary<Line, Dictionary<int, double>>();
        Line last;
        string lastTopic;
        bool askedWhich;

        /// <param name="reader">Optional. Share one between characters that use the same model to save memory.</param>
        public Conversation(Character character, WordReader reader = null)
        {
            this.character = character;
            this.reader = reader ?? character.CreateReader();
        }

        /// <summary>The character's answer to what the player typed.</summary>
        public Reply Answer(string message)
        {
            message = message ?? "";
            string plain = Rules.Plain(message);
            if (Rules.InCrisis(plain)) return Help(1);
            if (Rules.SomeoneDiedBySuicide(plain))
            {
                var both = Help(1);
                both.text = character.Condolences + " " + both.text;
                return both;
            }
            if (Rules.SomeoneDied(plain)) return Say(new Line { text = character.Condolences }, "Sadness", 1);

            string smiley = Rules.Smiley(message);
            string shortAnswer = smiley == "Agree" ? "Yes" : smiley == "Refuse" ? "No" : Rules.ShortAnswer(plain);
            if (FollowUp(shortAnswer) is Line followUp) return Say(followUp, lastTopic, 1);
            if (smiley != null) return AnswerAbout(smiley, message, 1);
            if (WordReader.Clean(message).Length == 0) return plain.Length == 0 ? NotUnderstood(message, 0) : AnswerAbout("Reaction", message, 1); // only laughter

            var chances = reader.Chances(character.NameAsLume(message));
            int crisis = Array.IndexOf(reader.intents, "Crisis"), same = Array.IndexOf(reader.intents, lastTopic);
            double danger = crisis < 0 ? 0 : chances[crisis];
            // A message is more likely to be about the same topic as the last line. A long one that points nowhere must show it.
            bool leans = LeansBack(plain) || same >= 0 && chances[same] * 2 >= chances.Max();
            if (same >= 0 && leans && Array.IndexOf(QuickTopics, lastTopic) < 0) chances[same] = Math.Min(1, chances[same] * character.staysOnTopic);
            int best = 0;
            for (int i = 1; i < chances.Length; i++) if (chances[i] > chances[best]) best = i;
            if (danger > MaybeCrisis || best == crisis) return Help((float)danger);

            if (Rules.PointsBack(plain) && StillAboutLast(message, (float)chances[best]) is Reply back) return back;

            string topic = reader.intents[best];
            float chance = (float)chances[best];
            if (topic == Character.Unknown || chance < (character.sureEnough > 0 ? character.sureEnough : reader.minScore)) return StillAboutLast(message, chance) ?? AskWhich(chances, best) ?? NotUnderstood(message, chance);
            if (plain.Split(' ').Length <= 5 && FollowUp(topic == "Agree" ? "Yes" : topic == "Refuse" ? "No" : null) is Line follow) return Say(follow, lastTopic, chance);
            return AnswerAbout(topic, message, chance);
        }

        Reply AnswerAbout(string topic, string message, float chance)
        {
            var lines = LinesOf(topic);
            if (lines.Count > 0) return Say(Choose(lines, message), topic, chance);
            if (StillAboutLast(message, chance) is Reply still) return still;
            var reply = NotUnderstood(message, chance);
            reply.missingTopic = topic;
            return reply;
        }

        /// <summary>"Where is it?" says nothing about a dragon, but right after a dragon line, another one written for "where" fits.</summary>
        Reply? StillAboutLast(string message, float chance)
        {
            var lines = lastTopic == null || lastTopic == Character.Unknown || !LeansBack(Rules.Plain(message)) ? null : WrittenFor(message, LinesOf(lastTopic));
            return lines == null || lines.Count == 0 ? (Reply?)null : Say(Choose(lines, message), lastTopic, chance);
        }

        /// <summary>Short, or with a word such as "it": a message that may be about whatever was said last.</summary>
        static bool LeansBack(string plain) => Rules.PointsBack(plain) || plain.Split(' ').Length <= 5;

        Reply NotUnderstood(string message, float chance)
        {
            askedWhich = false;
            string word = WordToGiveBack(message);
            var lines = LinesOf(Character.Unknown);
            if (word == null) lines.RemoveAll(l => l.text.Contains("{word}"));
            if (lines.Count == 0) lines.Add(new Line { text = "..." });
            var reply = Say(Choose(lines, null), Character.Unknown, chance);
            if (word != null) reply.text = (reply.text.StartsWith("{word}", StringComparison.Ordinal) ? char.ToUpperInvariant(word[0]) + word.Substring(1) + reply.text.Substring(6) : reply.text).Replace("{word}", word);
            reply.understood = false;
            return reply;
        }

        /// <summary>"Is it about the weather or the dragon?", when the best guess is one of the character's topics.</summary>
        Reply? AskWhich(double[] chances, int best)
        {
            if (askedWhich || string.IsNullOrEmpty(character.AskWhich) || chances[best] <= AskWhichTopic) return null;
            var two = Enumerable.Range(0, chances.Length).OrderByDescending(i => chances[i]).Select(i => character.Find(reader.intents[i]))
                .Where(t => t != null && !string.IsNullOrEmpty(t.about)).Take(2).ToList();
            if (two.Count < 2 || two[0].intent != reader.intents[best]) return null;
            var reply = Say(new Line { text = character.AskWhich.Replace("{a}", two[0].about).Replace("{b}", two[1].about) }, Character.Unknown, (float)chances[best]);
            reply.understood = false;
            askedWhich = true;
            return reply;
        }

        Reply Help(float chance)
        {
            last = null;
            lastTopic = null;
            return new Reply { text = character.Help, mood = "", topic = "Crisis", chance = chance, needsHelp = true, understood = true };
        }

        Reply Say(Line line, string topic, float chance)
        {
            last = line;
            lastTopic = topic;
            askedWhich = false;
            return new Reply { text = line.text, mood = line.mood ?? "", topic = topic, chance = chance, understood = true };
        }

        /// <summary>What the last line has ready for "Yes", "No" or "Why", or null.</summary>
        Line FollowUp(string answer)
        {
            string text = last == null ? null : answer == "Yes" ? last.ifYes : answer == "No" ? last.ifNo : answer == "Why" ? last.ifWhy : null;
            return string.IsNullOrEmpty(text) ? null : new Line { text = text, mood = last.mood };
        }

        List<Line> LinesOf(string topic) =>
            character.topics.Where(t => t.intent == topic).SelectMany(t => t.lines).Where(l => !string.IsNullOrWhiteSpace(l.text)).ToList();

        /// <summary>First a line written for a word of the message, then the others. Lines already said wait until the topic runs out.</summary>
        Line Choose(List<Line> lines, string message)
        {
            var special = WrittenFor(message, lines);
            var general = lines.Where(l => !Words(l.when).Any()).ToList();
            var options = special.Count > 0 ? special : general.Count > 0 ? general : lines;
            if (options.All(said.Contains)) foreach (var l in options) said.Remove(l);
            options = options.Where(l => !said.Contains(l)).ToList();

            var chosen = options[0];
            if (message != null && options.Count > 1)
            {
                var words = reader.Vector(message);
                double most = 0;
                foreach (var line in options)
                {
                    if (!vectors.TryGetValue(line, out var his)) vectors[line] = his = reader.Vector(line.text);
                    double shared = words.Sum(w => his.TryGetValue(w.Key, out double value) ? w.Value * value : 0);
                    if (shared > most + 1e-9) { most = shared; chosen = line; }
                }
            }
            said.Add(chosen);
            return chosen;
        }

        /// <summary>The lines not said yet that ask for a word this message has.</summary>
        List<Line> WrittenFor(string message, List<Line> lines)
        {
            string plain = " " + Rules.Plain(message == null ? "" : WordReader.Clean(message)) + " ";
            return lines.Where(l => !said.Contains(l) && Words(l.when).Any(w => plain.Contains(" " + w + " "))).ToList();
        }

        static IEnumerable<string> Words(string when) => (when ?? "").Split(',').Select(Rules.Plain).Where(w => w.Length > 0);

        /// <summary>The rarest word of the message, for lines with {word}, or null.</summary>
        string WordToGiveBack(string message)
        {
            if (Rules.IsRude(Rules.Plain(message))) return null;
            return Letters.Matches(WordReader.Clean(character.NameAsLume(message))).Cast<Match>().Select(m => m.Value)
                .Where(w => w.Length >= 4 && w.Length <= 16 && w.IndexOf('\'') < 0 && w != "lume" && reader.Rarity(w) >= RareWord)
                .OrderByDescending(w => w.Length).FirstOrDefault();
        }
    }
}
