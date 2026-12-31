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
        const double Common = 5.5;         // "that", "here"
        const int Short = 5;               // words

        /// <summary>These come and go in one message, so the next one is not more likely to be about them.</summary>
        static readonly string[] QuickTopics = { Character.Unknown, "Greeting", "Goodbye", "Crisis", "Thanks", "Testing", "Agree", "Refuse", "Reaction", "Swear" };
        /// <summary>After these, the character does not ask about something else.</summary>
        static readonly string[] NoQuestions = { "Goodbye", "Crisis", "Sadness", "PetLoss", "Worry", "PlayerAngry", "LeaveAlone", "Wait", "Scared", "Medicine", "Insult", "Swear", "Lewd" };
        /// <summary>What people say when they are asked something, so not a new subject.</summary>
        static readonly string[] Replies = { Character.Unknown, "Agree", "Refuse", "Reaction", "Understood", "PlayerUnsure", "AboutMe", "AskName", "DontCare" };
        /// <summary>Questions that want one kind of answer: "I'll have the stew. How much is it?"</summary>
        static readonly string[] Precise = { "much", "where", "who", "when", "why" };
        static readonly Regex Supposes = new Regex(@"^(i think|i guess|i say|id say|maybe|probably|perhaps|acho|eu acho|talvez|deve ser|provavelmente|eu diria)\b");
        static readonly Regex Letters = new Regex(@"[^\W\d_]+(?:'[^\W\d_]+)*", RegexOptions.CultureInvariant);

        readonly Character character;
        readonly WordReader reader;
        readonly HashSet<object> said = new HashSet<object>(); // lines and follow-ups
        readonly Dictionary<Line, Dictionary<int, double>> vectors = new Dictionary<Line, Dictionary<int, double>>();
        Line last;      // what was said last
        Line open;      // the line of the character that the talk is about: its follow-ups are waiting
        Line asking;    // the question the character just asked: open, with its follow-ups waiting
        Line before;    // the one before it: a word of it can still bring the talk back
        string lastTopic;
        bool askedWhich;

        /// <param name="reader">Optional. Share one between characters that use the same model to save memory.</param>
        public Conversation(Character character, WordReader reader = null)
        {
            this.character = character;
            this.reader = reader ?? character.CreateReader();
        }

        /// <summary>A message, or one sentence of it, and what it seems to be about.</summary>
        static readonly Regex That = new Regex(@"\bq\b", RegexOptions.CultureInvariant);
        static readonly Regex InThe = new Regex(@"\bno\b", RegexOptions.CultureInvariant);

        sealed class Reading
        {
            public string text, plain, question, remark, topic;
            /// <summary>Where a "no" counts. Not the Portuguese "no", which means "in the", and not what comes after a "but".</summary>
            public string says;
            public string[] words;
            public List<string> telling, subjects;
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
            bool answered = asking != null;
            full = false;
            var reply = Respond(message ?? "");
            asking = null;
            if (reply.understood && reply.chance >= Sure) talked.Add(reply.topic);
            return Ask(reply, message ?? "", answered);
        }

        /// <summary>A talk is not only answers: after some of them, the character asks something, too.</summary>
        Reply Ask(Reply reply, string message, bool answered)
        {
            if (reply.needsHelp || last == null || Array.IndexOf(NoQuestions, reply.topic) >= 0 || reply.text.IndexOf('?') >= 0 || Rules.WantsToHear(Rules.Plain(reply.text))) return reply;
            if (full || string.Equals(reply.mood, "sad", StringComparison.OrdinalIgnoreCase)) return reply; // "it still hurts" is not the moment for "buttons or zippers?"
            if (answered && Rules.Question(Rules.Plain(message), message.TrimEnd().EndsWith("?", StringComparison.Ordinal)) != null) return reply; // the player asks: one question at a time
            var chances = reader.Chances(character.NameAsLume(message));
            if (NoQuestions.Sum(t => Array.IndexOf(reader.intents, t) is int i && i >= 0 ? chances[i] : 0) > Guess) return reply; // "today was awful" is not the moment for "do you play cards?"
            var words = Rules.Plain(message).Split(' ');
            var questions = LinesOf(Character.Asks).Where(l => !said.Contains(l) && !l.followUps.Any(f => Entries(f.when).Any(e => e[0].Any(k => char.IsLetter(k[0]) && Rarest(k) >= 6 && Has(words, k))))).ToList(); // "my dog" has already told about the animal at home
            words = words.Concat(Rules.Plain(reply.text).Split(' ')).ToArray();
            var fitting = questions.Where(l => Entries(l.when).Any(e => e[0].Any(k => Has(words, k)))).ToList();
            if (fitting.Count == 0) fitting = questions.Where(l => Entries(l.when).Count == 0).ToList();
            if (fitting.Count == 0) return reply;
            var question = fitting[message.Sum(c => c) % fitting.Count];
            said.Add(question);
            reply.text += " " + question.text;
            before = open;
            open = asking = question;
            last = new Line { text = reply.text, mood = last.mood, when = last.when };
            return reply;
        }

        Reply Respond(string message)
        {
            if (Rules.InCrisis(Rules.Plain(message))) return Help(1);
            message = Rules.Simply(message, asking != null);
            if (asking != null) message = Rules.SplitBack(message);
            string plain = Rules.Plain(message);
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
            if (asking != null && open == asking && whole.question == null && AnswerAfterRemark(message) is string answerOnly && Danger(whole) <= MaybeCrisis && whole.topic != "Crisis") return Respond(answerOnly);
            if (asking != null && open == asking && whole.question == null && AboutTheReply(whole, plain))
            { // "Under table four? John! Come out!"
                open = LinesOf(Character.Asks).Contains(before) ? null : before;
                asking = null;
                if (Array.IndexOf(Rules.Replies, whole.remark) >= 0 && LinesOf(Character.LastLine).Any(l => Match(l.when, whole) >= 20) && Danger(whole) <= MaybeCrisis && AboutLastLine(whole) is Reply heard) return heard; // "Relax!"
            }
            bool answers = (whole.question == null || asking == null && (whole.question == "is" || whole.question == "really") && Rules.Question(plain, false) == null) && Waiting(open).Any(f => Entries(f.when).Any(IsAnything)); // the character asked something, and any answer will do
            if (!Rules.IsHarmless(shortAnswer, last?.text) && (Danger(whole) > MaybeCrisis || whole.topic == "Crisis")) return Help((float)Danger(whole)); // not after a plain "I want to"

            string turned = asking == null ? null : TurnsBack(whole) ? "?back" : Rules.WhyDoYouAsk(plain) ? "?why" : null;
            if (turned != null && open == asking && Waiting(open).FirstOrDefault(f => Entries(f.when).Any(e => e.Any(p => p.Contains(turned)))) is FollowUp own) return Go(own, whole); // "And you?"

            // "That's a lot. Do you have a cheaper one?": the last question is what waits for an answer. Without one, the last sentence.
            var sentences = Rules.Sentences(character.NameAsLume(message)).Where(p => WordReader.Clean(p).Length > 0).ToList(); // not the laughter
            var parts = sentences.Count > 1 ? sentences.Select(Read).ToList() : new List<Reading>();
            if (parts.FirstOrDefault(p => p.topic == "Crisis" && p.chance > SentenceInCrisis) is Reading danger) return Help(danger.chance);
            if (parts.Any(p => p.question != null) && parts.Any(p => p.question == null) && Waiting(open).FirstOrDefault(f => Entries(f.when).Any(IsAnything)) is FollowUp any
                && (parts.Where(p => p.question == null).Select(FollowUpWith).FirstOrDefault(f => f != null) ?? (open == asking && parts[0].question == null && parts[0].brings && !Rules.AboutSomebodyElse(parts[0].plain, Rules.Plain(asking.text)) ? Go(any, whole) : (Reply?)null)) is Reply first)
            { // "A little. What do you play for?": something about the answer, and something about the question
                bool answersFirst = parts[0].question == null;
                var line = last;
                var rest = Respond(string.Join(" ", parts.Where(p => p.question != null).Select(p => p.text)));
                if (rest.needsHelp) return rest;
                if (!rest.understood) { last = line; return first; }
                rest.text = answersFirst ? first.text + " " + rest.text : rest.text + " " + first.text;
                last = new Line { text = rest.text, mood = last.mood, when = last.when, followUps = last.followUps };
                return rest;
            }
            if (sentences.Count > 1 && parts[0].Words <= 2 && parts[1].Words >= 3 && (parts[0].question == "is" || parts[0].question == "really" && parts[0].echoes) && parts.Skip(1).All(p => p.question == null)) return Respond(string.Join(" ", parts.Skip(1).Select(p => p.text))); // "Write? I'd rather talk to him"
            if (answers && open == asking && AnswerAndMore(parts) is Reply two) return two;
            if (answers && FollowUpWith(whole) is Reply word) return word;
            if (answers && asking == null && parts.Count > 1 && parts[parts.Count - 1].Words >= 3 && parts.All(p => p.question == null) && Surely(parts[parts.Count - 1]) is List<Line> known) return SayWhatItKnows(known, parts[parts.Count - 1]); // "Never mind. Bring me the stew"
            if ((asking != null && whole.question == null || sentences.Count < 2 && !answers) && AskedAbout(whole, false) is Reply asked) return asked;
            if (answers && !(parts.Count > 0 && parts[0].question != null) && !(whole.chance >= .55f && !Supposes.IsMatch(plain) && LinesOf(whole.topic).Count > 0 && Array.IndexOf(Replies, whole.topic) < 0) && Waiting(open).FirstOrDefault(f => Entries(f.when).Any(IsAnything)) is FollowUp next) return Go(next, whole);
            if (sentences.Count > 1)
            {
                var end = parts[parts.Count - 1];
                var main = parts.LastOrDefault(p => p.question != null) ?? end;
                if (main.telling.Count == 0 && main.Words <= 3 && !Rules.PointsBack(main.plain) && whole.brings && AskedAbout(whole, false) is Reply given) return given; // "Have a bite! Well?"
                if (main != end && AskedAbout(main, false) is Reply answered) return answered; // "Have you seen my brother? He went up the mountain."
                if (main != end && (AskedAbout(end, false) ?? (Array.IndexOf(QuickTopics, end.topic) < 0 ? About(end, true) : null)) is Reply request) return request; // "Who says? Fine, bring me a bowl."
                bool alone = !main.leans || main.telling.Any(w => Array.IndexOf(SaysLittle, w) < 0); // it says by itself what it is about
                main.leans |= whole.echoes; // "Your third roof? What happened to the others?"
                if ((AskedAbout(main, false) ?? Special(main) ?? About(main, true) ?? (alone ? null : AskedAbout(whole, false))) is Reply answer) return answer;
                var others = parts.Where(p => p != main && Array.IndexOf(QuickTopics, p.topic) < 0).OrderByDescending(p => p.chance).ToList();
                if (!main.brings) // "I need a sword. Do you know where?"
                    foreach (var part in others) if (About(part, true) is Reply sure) return sure;
                if (alone && AskedAbout(whole, false) is Reply together) return together; // "The left shoe? Who started it?"
                if (last == null && main.chance < Guess && whole.understood && whole.chance >= Sure && LinesOf(whole.topic).Count > 0) return AnswerAbout(whole.topic, whole, whole.chance) ?? NotUnderstood(message, whole.chance); // "Good evening, I just got here"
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
            string without = character.WithoutName(text); // "hey Mira, how much is a room?"
            if (without != null)
            {
                int crisis = Array.IndexOf(reader.intents, "Crisis");
                double danger = crisis < 0 ? 0 : chances[crisis];
                chances = reader.Chances(without);
                if (crisis >= 0) chances[crisis] = Math.Max(chances[crisis], danger);
                plain = Rules.Plain(without);
            }
            if (character.IsPortuguese) plain = That.Replace(plain, "que"); // "o q vc quer"
            int same = Array.IndexOf(reader.intents, lastTopic);
            // A message is more likely to be about the same topic as the last line. A long one that points nowhere must show it.
            var r = new Reading { text = text, plain = plain, words = Rules.Plain(WordReader.Clean(text)).Split(' '), chances = chances, question = Rules.Question(plain, text.TrimEnd().EndsWith("?")) };
            if (r.question == null) r.remark = Rules.Remark(plain);
            r.says = Regex.Replace(character.IsPortuguese && plain != "no" ? InThe.Replace(plain, "em") : plain, "(?<=\\w) (?:but|mas) .*", ""); // "a sandwich, but don't touch the ham" is no "no"
            var line = Roots(last?.text + " " + open?.text);
            var telling = Rules.Plain(WordReader.Clean(text).Replace('\'', ' ')).Split(' ').Where(w => w.Length >= 4 && reader.Rarity(w) >= Telling).ToList();
            r.telling = telling;
            r.echoes = telling.Any(w => line.Contains(Root(w)));
            r.brings = telling.Any(w => !line.Contains(Root(w)));
            if (r.echoes && !r.brings && (r.question == "is" || r.question == "you" || r.question == "have") && !Rules.PointsBack(plain)) r.question = "really"; // "a dwarf proposed to a barrel?", right after hearing it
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
            r.understood && !OnlyRepeats(r) && r.topic != lastTopic && (r.brings || !Rules.PointsBack(r.plain) || r.chance >= (talked.Contains(r.topic) ? (float)Sure : .6f)) && LinesOf(r.topic).Count > 0 && r.chance >= (r.question != null && Array.IndexOf(QuickTopics, r.topic) >= 0 ? .5f : surely || !r.brings ? (float)Sure : r.question != null ? .28f : (float)Guess) && !IsBare(r) ? AnswerAbout(r.topic, r, r.chance) : null;

        /// <summary>"Nervous about what?", right after "I'm nervous": a short question with nothing new in it is about the last line.</summary>
        static bool OnlyRepeats(Reading r) => r.question != null && r.echoes && !r.brings && r.Words <= 5 && r.chance < .6f;

        /// <summary>A line about the topic that waits for a word of the message: "how much is it?" about the rooms.</summary>
        Reply? Special(Reading r) => r.understood && r.chance >= Guess && LinesOf(r.topic).Any(l => !said.Contains(l) && Match(l.when, r, null, true) > 0) ? AnswerAbout(r.topic, r, r.chance) : null;

        /// <summary>"Why?" or "what label?" cannot be about anything but the last line.</summary>
        static bool IsBare(Reading r) => r.question != null && ((r.question == "mean" || r.question == "really") && r.Words <= 6 || r.question != "is" && (r.Words <= 2 && (r.telling.Count == 0 || r.chance < .3f) || r.Words <= 5 && r.chance < Sure && r.telling.All(w => Array.IndexOf(SaysLittle, w) >= 0))) && r.chance < .6f;

        /// <summary>The answer, when it is clear what the message or the sentence is about. Null otherwise.</summary>
        Reply? Understand(Reading r)
        {
            if (!(r.understood && LinesOf(r.topic).Any(l => Match(l.when, r, null, true) > 0)) && Mentions(r) is Reply mentioned) return mentioned;
            if (r.question != null)
            {
                if (About(r, false) is Reply other) return other;
                if ((r.leans || !r.understood) && AskedAbout(r, !r.brings || r.echoes) is Reply asked) return asked;
                if ((IsBare(r) || r.topic != lastTopic && (r.chance < Guess || !r.brings && Rules.PointsBack(r.plain))) && (StillAboutLast(r) ?? AboutLastLine(r)) is Reply bare) return bare;
            }
            if (Rules.PointsBack(r.plain) && StillAboutLast(r) is Reply back) return back;
            if (!r.understood) return StillAboutLast(r);
            if (r.question == null && r.chance < Sure && (r.leans && (r.echoes || !r.brings) || r.Words <= 7 && Remarks(r).Any(l => Match(l.when, r, null, true) >= TellingWord)) && Remarks(r).Any() && AboutLastLine(r) is Reply reaction) return reaction; // "poor baker"
            // "Do you have a stable?" gets no answer from a general line about rooms. One about having things does better.
            if (last != null && r.chance < (r.question != null ? Sure : Guess) && r.topic != lastTopic && !LinesOf(r.topic).Any(l => Match(l.when, r, null, true) > 0)
                && LinesOf(Character.LastLine).Any(l => Match(l.when, r) >= 20) && (StillAboutLast(r) ?? AboutLastLine(r)) is Reply kind) return kind;
            if (r.question == null && r.leans && !r.brings && r.chance < Guess && r.topic != lastTopic && AboutLastLine(r) is Reply remark) return remark; // "that's sad"
            if (r.question != null && r.echoes && (r.chance < Sure || OnlyRepeats(r)) && r.topic != lastTopic && AboutLastLine(r) is Reply echo) return echo;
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

        /// <summary>What was written for this very message: a follow-up of the line the talk is about, or something the character knows.
        /// One with a word of the message or, when asked for, the kind of question.</summary>
        Reply? AskedAbout(Reading r, bool anyQuestion)
        {
            bool other = r.brings && r.understood && r.topic != lastTopic; // "I want some stew" after a room: "want" is not enough
            bool declines = Rules.WithoutNotWanting(r.text) != null;       // "I don't want it" has the word "want"
            var waiting = Waiting(open);
            if (asking != null) waiting.AddRange(Waiting(before)); // "how many?" is about the answer, not about the question after it
            waiting.RemoveAll(f => Contradicts(f, r));
            var knows = LinesOf(Character.Knows).Where(l => !said.Contains(l)).ToList();
            if (asking != null && open == asking && r.question != null) waiting.RemoveAll(f => !f.when.Contains("?")); // a question is no answer
            if (declines) { waiting.RemoveAll(f => !Entries(f.when).Any(HasNot)); knows.RemoveAll(l => !Entries(l.when).Any(HasNot)); }

            // An answer to the character's own question is seldom about something else: "big hairy spiders" is not about a big cheese.
            if (asking != null && open == asking && r.question == null && r.Words <= 4 && waiting.Any(f => Entries(f.when).Any(IsAnything))) knows.Clear(); // "my guitar" says little, and the question says what it means
            if (asking != null && open == asking && r.question == null) knows.RemoveAll(l => Unexplained(l, r) * 2 > 10 * r.telling.Count);

            FollowUp chosen = null;
            int most = 0;
            foreach (var f in waiting) { int m = Weigh(f, Match(f.when, r, null, true, other)); if (m > most) { most = m; chosen = f; } }
            if (most < TellingWord && Known(knows, Both, l => Tells(l, r) - 15 * OtherSubjects(l, r), l => Unexplained(l, r)) is List<Line> about) return SayWhatItKnows(about, r); // "the baker? who is he?" is about the baker, whatever was said last
            if (chosen == null) chosen = Waiting(before).FirstOrDefault(f => Match(f.when, r, null, true, true) > 0);
            if (most < TellingWord && open != null && Rules.PointsBack(r.plain) && InContext(knows, r, true) is List<Line> him) return SayWhatItKnows(him, r); // "did he die here?", right after a line about the cook
            if (chosen == null && anyQuestion && open != null)
            {
                most = 0;
                foreach (var f in waiting) { int m = Weigh(f, Match(f.when, r, null, false, false)); if (m > most) { most = m; chosen = f; } }
                if (chosen == null && r.question != null && InContext(knows, r, false) is List<Line> back) return SayWhatItKnows(back, r); // "Who is he?"
            }
            return chosen == null ? (Reply?)null : Go(chosen, r);
        }

        /// <summary>The character said something and then asked something. This is about the first: it repeats a word of it, speaks to the character or tells somebody to do something.</summary>
        bool AboutTheReply(Reading r, string plain)
        {
            if (Supposes.IsMatch(plain) || Waiting(asking).Any(f => !Entries(f.when).Any(IsAnything) && Match(f.when, r) > 0)) return false;
            if (r.remark == "you" || r.remark == "give" || r.remark != "correct" && Array.IndexOf(Rules.Replies, r.remark) >= 0 || Rules.Comments(plain) || Rules.AboutSomebodyElse(plain, Rules.Plain(asking.text))) return true;
            if (r.remark == "correct" && !Waiting(asking).Any(f => Entries(f.when).Any(e => e[0].Any(k => k == "no" || k == "nao")))) return true;
            var asked = Roots(asking.text);
            var said = Roots(last.text);
            return r.telling.Any(w => said.Contains(Root(w)) && !asked.Contains(Root(w)));
        }

        /// <summary>"One meter is a lot! My name is Rafa": something about the reply and then the answer. The answer, or null.</summary>
        string AnswerAfterRemark(string message)
        {
            var sentences = Rules.Sentences(message).Where(p => WordReader.Clean(p).Length > 0).ToList();
            if (sentences.Count < 2) return null;
            var parts = sentences.Select(Read).ToList();
            var end = parts[parts.Count - 1];
            bool answer = end.question == null && (end.brings || Waiting(asking).Any(f => !Entries(f.when).Any(IsAnything) && Match(f.when, end) > 0)) && !AboutTheReply(end, end.plain);
            return answer && parts.Take(parts.Count - 1).All(p => p.question == null && AboutTheReply(p, p.plain)) && parts.All(p => Danger(p) <= MaybeCrisis) ? end.text : null;
        }

        /// <summary>"By the fire. My dad wants a beer": an answer, and then something that the character knows about. Null when it is not both.</summary>
        Reply? AnswerAndMore(List<Reading> parts)
        {
            if (asking == null || parts.Count != 2 || parts[1].Words < 4 || parts.Any(p => p.question != null)) return null;
            var end = parts[1];
            bool Suits(Reading r) => Waiting(open).Any(f => !Entries(f.when).Any(IsAnything) && !Contradicts(f, r) && Match(f.when, r) > 0);
            if (!Suits(parts[0]) && Suits(end)) return null;
            if (!(Surely(end) is List<Line> more)) return null;
            if (!((FollowUpWith(parts[0]) ?? (Waiting(open).FirstOrDefault(f => Entries(f.when).Any(IsAnything)) is FollowUp any ? Go(any, parts[0]) : (Reply?)null)) is Reply first)) return null;
            asking = null;
            var second = SayWhatItKnows(more, end);
            second.text = first.text + " " + second.text;
            last = new Line { text = second.text, mood = last.mood, when = last.when, followUps = last.followUps };
            full = true;
            return second;
        }
        List<Line> Surely(Reading r) => Known(LinesOf(Character.Knows).Where(l => !said.Contains(l)).ToList(), Both, l => Tells(l, r) - 15 * OtherSubjects(l, r), l => Unexplained(l, r));
        bool full; // the reply has two lines already, and does not need a question

        /// <summary>"And you?", or "and do you snore?" after "Do you snore?".</summary>
        bool TurnsBack(Reading r)
        {
            if (r.question == "back") return true;
            if (r.question != "you" && r.question != "is" && r.question != "really" && Array.IndexOf(Rules.AboutYou, r.question) < 0 || r.telling.Count == 0) return false;
            var words = Rules.Plain(asking.text).Split(' ');
            return r.telling.All(w => words.Any(o => Rules.SameWord(o, w)));
        }

        /// <summary>"Yes, but badly": what comes with the "yes" says more.</summary>
        int Weigh(FollowUp f, int points) => Entries(f.when).Any(e => e.Length == 1 && (Array.IndexOf(e[0], "yes") >= 0 || Array.IndexOf(e[0], "sim") >= 0)) ? Math.Min(points, OneWord / 2 - 1) : points;

        /// <summary>"I never remember" is not the "remember" of somebody who does.</summary>
        bool Contradicts(FollowUp f, Reading r)
        {
            if (r.question != null) return false;
            bool unsure = Rules.IsUnsure(r.plain);
            if (!unsure && Rules.SaysYes(r.plain) && Entries(f.when).All(e => e.Length == 1 && e[0].Any(k => k == "no" || k == "nao" || k == "!") && !e[0].Any(k => k == "yes" || k == "sim"))) return true;
            return (unsure || Rules.SaysNo(r.says)) && Entries(f.when).Any(e => e.Length == 1 && e[0].Any(k => k == "yes" || k == "sim" || unsure && (k == "no" || k == "nao")) && !(unsure && e[0].Any(k => k == "maybe" || k == "talvez")));
        }

        /// <summary>The follow-up of the last line that waits for a word of the message.</summary>
        Reply? FollowUpWith(Reading r)
        {
            FollowUp chosen = null;
            int most = 0;
            foreach (var f in Waiting(open)) { int m = Entries(f.when).Any(IsAnything) || Contradicts(f, r) ? 0 : Weigh(f, Match(f.when, r)); if (m > most) { most = m; chosen = f; } }
            return chosen == null ? (Reply?)null : Go(chosen, r);
        }

        List<FollowUp> Waiting(Line line)
        {
            if (line == null) return new List<FollowUp>();
            var waiting = line.followUps.Where(f => !said.Contains(f) && !string.IsNullOrWhiteSpace(f.text)).ToList();
            // A question gets one answer. After it, only "why do you ask?" is still about it.
            if (LinesOf(Character.Asks).Contains(line) && line.followUps.Any(f => said.Contains(f) && !f.when.Contains("?"))) waiting.RemoveAll(f => !f.when.Contains("?"));
            return waiting;
        }

        Reply Go(FollowUp f, Reading r)
        {
            said.Add(f);
            return Continue(new Line { text = f.text, mood = string.IsNullOrEmpty(f.mood) ? open.mood : f.mood }, lastTopic, r.chance);
        }

        /// <summary>What the character knows about someone or something in its last line.</summary>
        List<Line> InContext(List<Line> knows, Reading r, bool withWord)
        {
            foreach (var line in new[] { last, open, asking == null ? null : before })
            {
                if (line == null) continue;
                var context = Rules.Plain(line.text).Split(' ').Where(IsTelling).Concat(Entries(line.when).SelectMany(e => e[0])).ToArray(); // "do you visit him?", after what it said about "cousin"
                if (Known(knows, 1, l => Match(l.when, r, context, withWord)) is List<Line> found) return found;
            }
            return null;
        }

        /// <summary>The lines that suit best, or null when none is good enough.</summary>
        static List<Line> Known(List<Line> lines, int enough, Func<Line, int> points, Func<Line, int> less = null)
        {
            var scored = lines.Select(l => (line: l, points: points(l))).Where(s => s.points >= enough).Select(s => (s.line, points: s.points - (less == null ? 0 : less(s.line)))).ToList();
            if (scored.Count == 0) return null;
            int best = scored.Max(s => s.points);
            return scored.Where(s => s.points == best).Select(s => s.line).ToList();
        }

        /// <summary>How well something the character knows suits the message: the words it waits for, and those of the line itself.
        /// "How much is a new roof?" is answered by "A new roof costs two hundred coins", although it waits for "roof + fix".</summary>
        int Tells(Line line, Reading r)
        {
            int points = Match(line.when, r, null, true);
            var words = WordsOf(line);
            int others = r.telling.Count(w => words.Any(o => Rules.SameWord(o, w)) && !Entries(line.when).Any(e => e.Any(p => p.Any(k => k.Split(' ').Any(part => Rules.SameWord(part, w))))));
            if (points > 0) return points + 8 * Math.Min(others, 3);
            if (others == 0 || r.question == null) return 0;
            int own = 0;
            foreach (var entry in Entries(line.when))
                foreach (string key in entry[0]) if (key[0] != '?' && key[0] != '.' && key != "*" && key != "!" && IsTelling(key) && Has(r.words, key)) own = Math.Max(own, OneWord + 6);
            return own == 0 ? 0 : own + 20 * others;
        }

        /// <summary>The telling words of the message that have nothing to do with the line.</summary>
        int Unexplained(Line line, Reading r) =>
            (Array.IndexOf(Precise, r.question) >= 0 && !Entries(line.when).Any(e => e.Any(p => p.Any(k => Rules.AsksFor(k, r.question)))) ? 15 : 0) + 10 * r.telling.Count(w => !WordsOf(line).Any(own => Rules.SameWord(own, w)) && !Entries(line.when).Any(e => e.Any(p => p.Any(k => k.Split(' ').Any(part => Rules.SameWord(part, w) || Rules.AlikeWords(part, w))))));

        /// <summary>How many things the character has something to say about are in the message, and not in the line: "where does the dragon live?" is not about its own room.</summary>
        int OtherSubjects(Line line, Reading r)
        {
            if (subjects == null) subjects = new HashSet<string>(LinesOf(Character.Knows).SelectMany(l => Entries(l.when)).SelectMany(e => e[0]).Where(k => char.IsLetter(k[0]) && k.IndexOf(' ') < 0 && IsTelling(k) && Array.IndexOf(SaysLittle, k) < 0));
            if (r.subjects == null) r.subjects = r.telling.Where(w => subjects.Any(s => Rules.SameWord(s, w))).ToList();
            return r.subjects.Count(w => !WordsOf(line).Any(own => Rules.SameWord(own, w)) && !Entries(line.when).Any(e => e.Any(p => p.Any(k => k.Split(' ').Any(part => Rules.SameWord(part, w) || Rules.AlikeWords(part, w))))));
        }
        HashSet<string> subjects;

        string[] WordsOf(Line line)
        {
            if (!wordsOf.TryGetValue(line, out var words)) wordsOf[line] = words = Rules.Plain(line.text).Split(' ').Where(w => w.Length >= 4).ToArray();
            return words;
        }
        readonly HashSet<string> talked = new HashSet<string>(); // the topics the player was clearly on
        readonly Dictionary<Line, string[]> wordsOf = new Dictionary<Line, string[]>();

        Reply SayWhatItKnows(List<Line> lines, Reading r) => Say(Choose(lines, r), Character.Knows, r.chance);

        /// <summary>One telling word is enough when the message is not clearly about a topic: "and the baker?"</summary>
        Reply? Mentions(Reading r)
        {
            if (r.understood && r.chance >= Sure) return null;
            return Known(LinesOf(Character.Knows).Where(l => !said.Contains(l)).ToList(), 1, l => Match(l.when, r, null, true, true)) is List<Line> lines ? SayWhatItKnows(lines, r) : (Reply?)null;
        }

        /// <summary>What the character always has to say about its own last line: "why?" "Ask my mother, she started it."</summary>
        Reply? AboutLastLine(Reading r)
        {
            if (last == null && (r.question == null ? r.remark == null : r.question == "mean" || r.question == "really" || r.question == "more")) return null; // the first message can only be a question nobody wrote an answer to
            if (r.question == null && (!r.brings || r.echoes) && !Remarks(r).Any() && Waiting(open).FirstOrDefault(f => Entries(f.when).Any(IsAnything)) is FollowUp more) return Go(more, r);
            var lines = LinesOf(Character.LastLine).Where(l => r.question == null || !Entries(l.when).Any() || Entries(l.when).Any(e => e.Any(p => p.Any(k => k[0] == '?' || k == "!")))).ToList(); // "wow" is not for questions
            int most = lines.Select(l => Match(l.when, r)).DefaultIfEmpty(0).Max();
            var fitting = lines.Where(l => most > 0 && Match(l.when, r) == most).ToList();
            if (fitting.Count > 0 && fitting.All(said.Contains)) fitting = lines.Where(l => Fits(l.when, r)).ToList(); // rather another that fits than the same again
            // A remark, not a question: "poor thing", "four coins is too much".
            if (fitting.Count == 0 && r.question == null && (r.echoes || !r.brings && Rules.PointsBack(r.plain) || r.Words <= Short && WordToGiveBack(r.text) == null)) fitting = lines.Where(l => !Entries(l.when).Any()).ToList();
            if (fitting.Count == 0) return null;
            var line = Choose(fitting, r);
            if (line.followUps.Any(f => !string.IsNullOrWhiteSpace(f.text))) { before = open; open = line; foreach (var f in line.followUps) said.Remove(f); } // it asks something back
            var reply = Continue(line, Character.LastLine, r.chance);
            reply.understood = !r.brings || r.echoes || IsBare(r); // it fits, but a message with something new is still a good one to teach
            if (!reply.understood && r.understood && LinesOf(r.topic).Count == 0) reply.missingTopic = r.topic;
            return reply;
        }

        /// <summary>The lines about the last line that wait for a word of the message: "poor", "wow".</summary>
        IEnumerable<Line> Remarks(Reading r) => LinesOf(Character.LastLine).Where(l => Match(l.when, r, null, true) > 0);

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
            last = open = before = asking = null;
            lastTopic = null;
            return new Reply { text = character.Help, mood = "", topic = "Crisis", chance = chance, needsHelp = true, understood = true };
        }

        Reply Say(Line line, string topic, float chance)
        {
            before = open;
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

        /// <summary>What a line waits for: any of these, separated by commas. In each, all the parts between "+", and in each part any of the words between "/".</summary>
        List<string[][]> Entries(string when)
        {
            if (string.IsNullOrWhiteSpace(when)) return NoEntries;
            if (!entries.TryGetValue(when, out var found))
                entries[when] = found = when.Split(',').Select(e => e.Split('+').Select(p => p.Split('/').Select(Key).Where(k => k.Length > 0).ToArray()).Where(p => p.Length > 0).ToArray()).Where(e => e.Length > 0).ToList();
            return found;
        }
        static readonly List<string[][]> NoEntries = new List<string[][]>();
        readonly Dictionary<string, List<string[][]>> entries = new Dictionary<string, List<string[][]>>();

        /// <summary>"Why?" becomes "?why", "no" stays "no", "not" becomes "!" and "Coins" becomes "coins".</summary>
        static string Key(string entry)
        {
            entry = entry.Trim();
            string plain = Rules.Plain(entry);
            if (entry.EndsWith("...", StringComparison.Ordinal)) return "." + Rules.Remark(plain);
            return entry == "*" ? "*" : entry == "?" ? "??" : plain == "not" || plain == "nao" ? "!" : plain.Length > 0 && entry.EndsWith("?", StringComparison.Ordinal) ? "?" + (Rules.IsKind(plain) ? plain : Rules.Question(plain, true)) : plain;
        }

        static bool HasNot(string[][] entry) => entry.Any(p => Array.IndexOf(p, "!") >= 0);
        static bool IsAnything(string[][] entry) => entry.Length == 1 && entry[0][0] == "*";

        const int OneWord = 30, TellingWord = 36;
        const int Both = 50; // a word of the message and something else

        /// <summary>How well a line for these words and questions suits the message. 0 when it does not: the message, or for some of the parts the context, must have one of the entries.</summary>
        int Match(string when, Reading r, string[] context = null, bool withWord = false, bool onlyTelling = false)
        {
            int most = 0;
            foreach (var entry in Entries(when))
            {
                int sum = 0, words = 0, own = 0;
                foreach (var part in entry)
                {
                    int points = 0;
                    foreach (string key in part)
                    {
                        if (key == "*" || key == "no" && character.IsPortuguese && r.plain != "no") continue;
                        if (key == "??") { if (r.question != null) points = Math.Max(points, 16); continue; } // any question
                        if (key[0] == '.') { if (r.remark != null && r.remark == key.Substring(1)) { points = Math.Max(points, 20); own++; } continue; }
                        if (key[0] == '?') { if (r.question != null && Rules.SameQuestion(r.question, key.Substring(1))) { points = Math.Max(points, r.question == key.Substring(1) ? 20 : 12); if (context == null || r.question != "is" && r.question != "you" && r.question != "can") own++; } }
                        else if (key == "!") { if ((r.question == null || r.question == "is" || r.question == "you") && Rules.SaysNot(r.says)) { points = Math.Max(points, 20); own++; } }
                        else if ((key == "yes" || key == "sim") && r.question == null && Rules.SaysYes(r.plain) || key == "no" && r.question == null && Rules.SaysNo(r.says)) { points = Math.Max(points, OneWord / 2); own++; if (!onlyTelling) words++; }
                        else if (Has(r.words, key)) { points = Math.Max(points, Rarest(key) < Common && key.IndexOf(' ') < 0 ? OneWord / 2 : OneWord + (int)(3 * Math.Min(6, Math.Max(0, Rarest(key) - 5))) + 6 * key.Count(c => c == ' ')); own++; if (!onlyTelling || IsTelling(key)) words++; }
                        else if (entry.Length > 1 && key.IndexOf(' ') < 0 && r.words.Any(w => Rules.AlikeWords(w, key))) { points = Math.Max(points, OneWord); own++; if (!onlyTelling || IsTelling(key)) words++; }
                        else if (context != null && Has(context, key)) points = Math.Max(points, 10);
                    }
                    if (points == 0) { sum = 0; break; }
                    sum += points;
                }
                if (entry.Length == 1 && Array.IndexOf(entry[0], r.plain) >= 0) sum = Math.Max(sum, Both); // "Help!", and nothing else
                if (sum > most && own > 0 && (!withWord || words > 0) && (context == null || !BringsMore(r, entry, context))) most = sum;
            }
            return most;
        }

        /// <summary>"How much do they owe you?" is not about any "how much" of the last line, because nobody wrote about "owe".</summary>
        bool BringsMore(Reading r, string[][] entry, string[] context) =>
            r.words.Any(w => w.Length > 2 && reader.Rarity(w) >= Telling && !Rules.PointsBack(w) && Array.IndexOf(SaysLittle, w) < 0 && !Has(context, w) && !entry.Any(p => p.Any(k => k.Split(' ').Any(part => Rules.SameWord(part, w) || Rules.AlikeWords(part, w)))));
        static readonly string[] SaysLittle = "live lives lived mora moram vive happen happened happens aconteceu acontece houve called chama chamava exactly really lol haha kkk entao those these someone anyone anybody aquela aquele aquelas aqueles esses essas alguem".Split(' ');

        double Rarest(string key) => key.Split(' ').Max(w => reader.Rarity(w));
        bool IsTelling(string key) => key.IndexOf(' ') > 0 || Rarest(key) >= Telling;

        /// <summary>The message has the word, or the words one after the other.</summary>
        static bool Has(string[] words, string key)
        {
            if (key.IndexOf(' ') < 0) return words.Any(w => Rules.SameWord(w, key));
            var keys = key.Split(' ');
            for (int i = 0; i + keys.Length <= words.Length; i++)
            {
                int k = 0;
                while (k < keys.Length && Rules.SameWord(words[i + k], keys[k])) k++;
                if (k == keys.Length) return true;
            }
            return false;
        }

        /// <summary>The message has one of the words, asks one of the questions, or says no when the line is for "not".</summary>
        bool Fits(string when, Reading r) => Match(when, r) > 0;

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
