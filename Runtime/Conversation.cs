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
    /// One player talking to one character. Remembers the last line, so "yes", "no", "why" and "what label?" make sense,
    /// and does not repeat a line until its topic runs out.
    /// </summary>
    public sealed class Conversation
    {
        internal const double MaybeCrisis = 0.25;   // offering help by mistake is better than joking by mistake
        const double SentenceInCrisis = 0.4;        // one sentence alone says less than the whole message
        const double AskWhichTopic = 0.08; // a guess this weak becomes "is it about {a} or {b}?"
        const double Sure = 0.35;          // a question about the last line loses only to a topic this sure
        const double Guess = 0.2;          // below this, a question is more likely to be about the last line
        const double RareWord = 8.5;       // only a word this rare is worth giving back
        const double Telling = 7.2;        // a word this rare, in the line and in the message, means that the message is about the line
        const int Short = 5;               // words

        /// <summary>These come and go in one message, so the next one is not more likely to be about them.</summary>
        static readonly string[] QuickTopics = { Character.Unknown, "Greeting", "Goodbye", "Crisis", "Thanks", "Testing", "Agree", "Refuse", "Reaction", "Swear" };
        static readonly Regex Letters = new Regex(@"[^\W\d_]+(?:'[^\W\d_]+)*", RegexOptions.CultureInvariant);

        readonly Character character;
        readonly WordReader reader;
        readonly HashSet<object> said = new HashSet<object>(); // lines and follow-ups
        readonly Dictionary<Line, Dictionary<int, double>> vectors = new Dictionary<Line, Dictionary<int, double>>();
        Line last;      // what was said last
        Line open;      // the line of the character that the talk is about: its follow-ups are waiting
        string lastTopic;
        bool askedWhich;

        /// <param name="reader">Optional. Share one between characters that use the same model to save memory.</param>
        public Conversation(Character character, WordReader reader = null)
        {
            this.character = character;
            this.reader = reader ?? character.CreateReader();
        }

        /// <summary>A message, or one sentence of it, and what it seems to be about.</summary>
        sealed class Reading
        {
            public string text, plain, question, topic;
            public float chance;
            public double[] chances;
            public int best;
            /// <summary>Enough to answer about the topic.</summary>
            public bool understood;
            /// <summary>It has a telling word of the last line: "what label?" right after "didn't you read the label?".</summary>
            public bool echoes;
            /// <summary>It has a telling word that was not in the last line.</summary>
            public bool brings;
            /// <summary>Short, or with a word such as "it": it may be about whatever was said last.</summary>
            public bool leans;
            public int Words => plain.Split(' ').Length;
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
            if (AnswerTo(shortAnswer) is Line followUp) return Say(followUp, lastTopic, 1);
            if (smiley != null) return AnswerAbout(smiley, Read(message), 1) ?? NotUnderstood(message, 1, smiley);
            if (WordReader.Clean(message).Length == 0) return plain.Length == 0 ? NotUnderstood(message, 0) : AnswerAbout("Reaction", Read(message), 1) ?? NotUnderstood(message, 1, "Reaction"); // only laughter

            var whole = Read(message);
            if (Danger(whole) > MaybeCrisis || whole.topic == "Crisis") return Help((float)Danger(whole));

            // "That's a lot. Do you have a cheaper one?": the last question is what waits for an answer. Without one, the last sentence.
            var sentences = Rules.Sentences(character.NameAsLume(message)).Where(p => WordReader.Clean(p).Length > 0).ToList(); // not the laughter
            if (sentences.Count < 2 && AskedAbout(whole, false) is Reply asked) return asked;
            if (sentences.Count > 1)
            {
                var parts = sentences.Select(Read).ToList();
                if (parts.FirstOrDefault(p => p.topic == "Crisis" && p.chance > SentenceInCrisis) is Reading danger) return Help(danger.chance);
                var end = parts[parts.Count - 1];
                var main = parts.LastOrDefault(p => p.question != null) ?? end;
                if (main != end && Array.IndexOf(QuickTopics, end.topic) < 0 && About(end, true) is Reply request) return request; // "Who says? Fine, bring me a bowl."
                main.leans |= whole.echoes; // "Your third roof? What happened to the others?"
                if ((AskedAbout(main, false) ?? About(main, true) ?? AskedAbout(whole, false)) is Reply answer) return answer;
                var others = parts.Where(p => p != main && Array.IndexOf(QuickTopics, p.topic) < 0).OrderByDescending(p => p.chance).ToList();
                if (!main.brings) // "I need a sword. Do you know where?"
                    foreach (var part in others) if (About(part, true) is Reply sure) return sure;
                if (Understand(main) is Reply clear) return clear;
                bool quick = Array.IndexOf(QuickTopics, whole.topic) >= 0; // "great! and what's cooking?" is not about "great"
                if (!quick && Understand(whole) is Reply all) return all;
                foreach (var part in others) if (Understand(part) is Reply one) return one;
                if (AboutLastLine(main) is Reply still) return still;
                foreach (var part in parts) if (part.topic != Character.Unknown && Understand(part) is Reply hello) return hello;
            }
            return Understand(whole) ?? AboutLastLine(whole) ?? (whole.understood ? null : AskWhich(whole)) ?? NotUnderstood(message, whole.chance, whole.understood ? whole.topic : null);
        }

        Reading Read(string text)
        {
            string plain = Rules.Plain(text);
            var chances = reader.Chances(character.NameAsLume(text));
            int same = Array.IndexOf(reader.intents, lastTopic);
            // A message is more likely to be about the same topic as the last line. A long one that points nowhere must show it.
            var r = new Reading { text = text, plain = plain, chances = chances, question = Rules.Question(plain, text.TrimEnd().EndsWith("?")) };
            var line = Roots(last?.text + " " + open?.text);
            var telling = Rules.Plain(WordReader.Clean(text).Replace('\'', ' ')).Split(' ').Where(w => w.Length >= 4 && reader.Rarity(w) >= Telling).ToList();
            r.echoes = telling.Any(w => line.Contains(Root(w)));
            r.brings = telling.Any(w => !line.Contains(Root(w)));
            r.leans = r.echoes || Rules.PointsBack(plain) || r.Words <= Short;
            bool leans = r.leans || same >= 0 && chances[same] * 2 >= chances.Max();
            if (same >= 0 && leans && Array.IndexOf(QuickTopics, lastTopic) < 0) chances[same] = Math.Min(1, chances[same] * character.staysOnTopic);
            for (int i = 1; i < chances.Length; i++) if (chances[i] > chances[r.best]) r.best = i;
            r.topic = reader.intents[r.best];
            r.chance = (float)chances[r.best];
            r.understood = r.topic != Character.Unknown && r.chance >= (character.sureEnough > 0 ? character.sureEnough : reader.minScore);
            return r;
        }

        double Danger(Reading r)
        {
            int crisis = Array.IndexOf(reader.intents, "Crisis");
            return crisis < 0 ? 0 : r.chances[crisis];
        }

        /// <summary>The answer about another topic, when the message is surely about one.</summary>
        Reply? About(Reading r, bool surely) =>
            r.understood && r.topic != lastTopic && (r.brings || !Rules.PointsBack(r.plain) || r.chance >= .6f) && LinesOf(r.topic).Count > 0 && (r.chance >= Sure || !surely && r.brings && r.chance >= Guess) && !IsBare(r) ? AnswerAbout(r.topic, r, r.chance) : null;

        /// <summary>"Why?" or "what label?" cannot be about anything but the last line.</summary>
        static bool IsBare(Reading r) => r.question != null && ((r.question == "mean" || r.question == "really") && r.Words <= 6 || r.question != "is" && r.Words <= 2) && r.chance < .6f;

        /// <summary>The answer, when it is clear what the message or the sentence is about. Null otherwise.</summary>
        Reply? Understand(Reading r)
        {
            if (r.question != null)
            {
                if (About(r, false) is Reply other) return other;
                if ((r.leans || !r.understood) && AskedAbout(r, !r.brings || r.echoes) is Reply asked) return asked;
                if ((IsBare(r) || r.topic != lastTopic && (r.chance < Guess || !r.brings && Rules.PointsBack(r.plain))) && (StillAboutLast(r) ?? AboutLastLine(r)) is Reply bare) return bare;
            }
            if (Rules.PointsBack(r.plain) && StillAboutLast(r) is Reply back) return back;
            if (!r.understood) return StillAboutLast(r);
            if (r.question == null && r.leans && !r.brings && r.chance < Guess && r.topic != lastTopic && AboutLastLine(r) is Reply remark) return remark; // "that's sad"
            if (r.question != null && r.echoes && r.chance < Sure && r.topic != lastTopic && AboutLastLine(r) is Reply echo) return echo;
            if (r.Words <= Short && AnswerTo(r.topic == "Agree" ? "Yes" : r.topic == "Refuse" ? "No" : null) is Line follow) return Say(follow, lastTopic, r.chance);
            if (TurnsDown(r)) return AnswerAbout("Refuse", r, r.chance);
            return AnswerAbout(r.topic, r, r.chance);
        }

        /// <summary>"I don't want a room" is about rooms with or without the "not", so the "not" is the news. A line written for "not" comes before this.</summary>
        bool TurnsDown(Reading r)
        {
            if (r.Words > 7 || LinesOf("Refuse").Count == 0 || LinesOf(r.topic).Any(l => Fits(l.when, r))) return false;
            string without = Rules.WithoutNotWanting(r.text);
            if (without == null) return false;
            var chances = reader.Chances(character.NameAsLume(without));
            return Array.IndexOf(chances, chances.Max()) == r.best;
        }

        /// <summary>A line about the topic, or null when nobody wrote one.</summary>
        Reply? AnswerAbout(string topic, Reading r, float chance)
        {
            var lines = LinesOf(topic);
            if (lines.Count > 0) return Say(Choose(lines, r), topic, chance);
            if ((StillAboutLast(r) ?? (r.leans ? AboutLastLine(r) : null)) is Reply still) return still;
            // Nothing to say about the best guess. The second one may do.
            int next = Enumerable.Range(0, r.chances.Length).Where(i => r.chances[i] >= Math.Max(reader.minScore, chance / 2) && reader.intents[i] != topic && LinesOf(reader.intents[i]).Count > 0)
                .OrderByDescending(i => r.chances[i]).DefaultIfEmpty(-1).First();
            return next < 0 ? (Reply?)null : Say(Choose(LinesOf(reader.intents[next]), r), reader.intents[next], (float)r.chances[next]);
        }

        /// <summary>A follow-up of the line the talk is about: one with a word of the message or, when asked for, the kind of question.</summary>
        Reply? AskedAbout(Reading r, bool anyQuestion)
        {
            if (open == null) return null;
            var waiting = open.followUps.Where(f => !said.Contains(f) && !string.IsNullOrWhiteSpace(f.text)).ToList();
            if (Rules.WithoutNotWanting(r.text) != null) waiting.RemoveAll(f => !Entries(f.when).Any(IsNot)); // "I don't want it" has the word "want"
            bool other = r.brings && r.understood && r.topic != lastTopic; // "I want some stew" after a room: "want" is not enough
            var chosen = waiting.FirstOrDefault(f => HasWord(f.when, r, other)) ?? (anyQuestion ? waiting.FirstOrDefault(f => Fits(f.when, r)) : null);
            if (chosen == null) return null;
            said.Add(chosen);
            return Continue(new Line { text = chosen.text, mood = string.IsNullOrEmpty(chosen.mood) ? open.mood : chosen.mood }, lastTopic, r.chance);
        }

        /// <summary>What the character always has to say about its own last line: "why?" "Ask my mother, she started it."</summary>
        Reply? AboutLastLine(Reading r)
        {
            if (last == null) return null;
            var lines = LinesOf(Character.LastLine);
            var fitting = lines.Where(l => Fits(l.when, r)).ToList();
            // A remark, not a question: "poor thing", "four coins is too much".
            if (fitting.Count == 0 && r.question == null && (r.echoes || !r.brings && Rules.PointsBack(r.plain) || r.Words <= Short && WordToGiveBack(r.text) == null)) fitting = lines.Where(l => !Entries(l.when).Any()).ToList();
            if (fitting.Count == 0) return null;
            var reply = Continue(Choose(fitting, r), Character.LastLine, r.chance);
            reply.understood = !r.brings || r.echoes || IsBare(r); // it fits, but a message with something new is still a good one to teach
            if (!reply.understood && r.understood && LinesOf(r.topic).Count == 0) reply.missingTopic = r.topic;
            return reply;
        }

        /// <summary>"Where is it?" says nothing about a dragon, but right after a dragon line, another one written for "where" fits.</summary>
        Reply? StillAboutLast(Reading r)
        {
            var lines = lastTopic == null || lastTopic == Character.Unknown || !r.leans ? null : LinesOf(lastTopic).Where(l => !said.Contains(l) && Fits(l.when, r)).ToList();
            return lines == null || lines.Count == 0 ? (Reply?)null : Say(Choose(lines, r), lastTopic, r.chance);
        }

        Reply NotUnderstood(string message, float chance, string missingTopic = null)
        {
            askedWhich = false;
            string word = WordToGiveBack(message);
            var lines = LinesOf(Character.Unknown);
            if (word == null) lines.RemoveAll(l => l.text.Contains("{word}"));
            if (lines.Count == 0) lines.Add(new Line { text = "..." });
            var reply = Say(Choose(lines, null), Character.Unknown, chance);
            if (word != null) reply.text = (reply.text.StartsWith("{word}", StringComparison.Ordinal) ? char.ToUpperInvariant(word[0]) + word.Substring(1) + reply.text.Substring(6) : reply.text).Replace("{word}", word);
            reply.understood = false;
            reply.missingTopic = missingTopic;
            return reply;
        }

        /// <summary>"Is it about the weather or the dragon?", when the best guess is one of the character's topics.</summary>
        Reply? AskWhich(Reading r)
        {
            if (askedWhich || string.IsNullOrEmpty(character.AskWhich) || r.chance <= AskWhichTopic) return null;
            var two = Enumerable.Range(0, r.chances.Length).OrderByDescending(i => r.chances[i]).Select(i => character.Find(reader.intents[i]))
                .Where(t => t != null && !string.IsNullOrEmpty(t.about)).Take(2).ToList();
            if (two.Count < 2 || two[0].intent != r.topic) return null;
            var reply = Say(new Line { text = character.AskWhich.Replace("{a}", two[0].about).Replace("{b}", two[1].about) }, Character.Unknown, r.chance);
            reply.understood = false;
            askedWhich = true;
            return reply;
        }

        Reply Help(float chance)
        {
            last = open = null;
            lastTopic = null;
            return new Reply { text = character.Help, mood = "", topic = "Crisis", chance = chance, needsHelp = true, understood = true };
        }

        Reply Say(Line line, string topic, float chance)
        {
            open = line;
            lastTopic = topic;
            return Continue(line, topic, chance);
        }

        /// <summary>Says something more about the same line, which stays open to other questions.</summary>
        Reply Continue(Line line, string topic, float chance)
        {
            last = line;
            askedWhich = false;
            return new Reply { text = line.text, mood = line.mood ?? "", topic = topic, chance = chance, understood = true };
        }

        /// <summary>What the last line has ready for "Yes", "No" or "Why", or null.</summary>
        Line AnswerTo(string answer)
        {
            string text = last == null ? null : answer == "Yes" ? last.ifYes : answer == "No" ? last.ifNo : answer == "Why" ? last.ifWhy : null;
            return string.IsNullOrEmpty(text) ? null : new Line { text = text, mood = last.mood, followUps = last.followUps };
        }

        List<Line> LinesOf(string topic) =>
            character.topics.Where(t => t.intent == topic).SelectMany(t => t.lines).Where(l => !string.IsNullOrWhiteSpace(l.text)).ToList();

        /// <summary>First a line written for a word of the message, then the others. Lines already said wait until the topic runs out.</summary>
        Line Choose(List<Line> lines, Reading r)
        {
            var special = r == null ? new List<Line>() : lines.Where(l => !said.Contains(l) && Fits(l.when, r)).ToList();
            var general = lines.Where(l => !Entries(l.when).Any()).ToList();
            var options = special.Count > 0 ? special : general.Count > 0 ? general : lines;
            if (options.All(said.Contains)) foreach (var l in options) said.Remove(l);
            options = options.Where(l => !said.Contains(l)).ToList();

            var chosen = options[0];
            if (r != null && options.Count > 1)
            {
                var words = reader.Vector(r.text);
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

        static IEnumerable<string> Entries(string when) => (when ?? "").Split(',').Select(w => w.Trim()).Where(w => Rules.Plain(w).Length > 0);

        /// <summary>The message has one of the words. "why?" and "not" are not words here.</summary>
        bool HasWord(string when, Reading r, bool onlyTelling = false)
        {
            string plain = Singular(Rules.Plain(WordReader.Clean(r.text)));
            return Entries(when).Any(w => !w.EndsWith("?") && !IsNot(w) && plain.Contains(Singular(Rules.Plain(w))) && (!onlyTelling || Rules.Plain(w).Split(' ').Any(part => reader.Rarity(part) >= Telling)));
        }

        /// <summary>The message has one of the words, asks one of the questions, or says no when the line is for "not".</summary>
        bool Fits(string when, Reading r) => HasWord(when, r) ||
            Entries(when).Any(w => w.EndsWith("?") ? r.question != null && Rules.Question(Rules.Plain(w), true) == r.question : IsNot(w) && (r.question == null || r.question == "is") && Rules.SaysNot(r.plain));

        /// <summary>"coins" and "coin" are the same word.</summary>
        static string Singular(string plain) => " " + string.Join(" ", plain.Split(' ').Select(w => w.Length > 3 && w.EndsWith("s") && !w.EndsWith("ss") ? w.Substring(0, w.Length - 1) : w)) + " ";

        static bool IsNot(string entry) => Rules.Plain(entry) is "not" or "nao";

        static HashSet<string> Roots(string text) => new HashSet<string>(text.Split(' ').Select(Rules.Plain).Select(Root));

        /// <summary>"coins" and "coin", "queimado" and "queimou" begin the same way.</summary>
        static string Root(string word) => word.Length > 5 ? word.Substring(0, 5) : word.TrimEnd('s');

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
