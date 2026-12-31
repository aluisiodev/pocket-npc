using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace PocketNpc
{
    /// <summary>What a character says when the player asks about something it just said.</summary>
    [Serializable]
    public sealed class FollowUp
    {
        [Tooltip("What the player asks, separated by commas. A question such as \"why?\", \"who?\", \"where?\", \"when?\", \"how?\", \"how much?\", \"what?\", \"what name?\", \"really?\", \"what do you mean?\" or \"is it?\" (any yes or no question) stands for every way of asking it. " +
            "\"not\" is any sentence that says no, \"don't worry...\" any remark of that kind and \"*\" any remark at all. Anything else is a word the message must have. \"baker + why?\" needs both, and \"baker/bread + why?\" one of the first two and the question.")]
        public string when = "";
        [TextArea(1, 3)] public string text = "";
        [Tooltip("Optional. Empty keeps the mood of the line.")] public string mood = "";
    }

    /// <summary>Something the character can say.</summary>
    [Serializable]
    public sealed class Line
    {
        [TextArea(1, 4)] public string text = "";
        [Tooltip("Optional. Words separated by commas. The line is only used, and comes first, when the message has one of them. " +
            "\"why?\", \"where?\", \"how much?\" and other questions stand for every way of asking, \"not\" for any sentence that says no and \"don't worry...\" for any remark of that kind. \"baker + why?\" needs both, and \"baker/bread + why?\" one of the first two and the question.")]
        public string when = "";
        [Tooltip("Optional. Any word your game understands, such as the name of a face or an animation.")]
        public string mood = "";
        [Tooltip("Optional. What the character says if the player answers this line with yes."), TextArea(1, 3)] public string ifYes = "";
        [Tooltip("Optional. What the character says if the player answers this line with no."), TextArea(1, 3)] public string ifNo = "";
        [Tooltip("Optional. What the character says if the player answers this line with why."), TextArea(1, 3)] public string ifWhy = "";
        [Tooltip("Optional. What the character says when the player asks about this line: \"what label?\", \"who wrote it?\". Each one is said once.")]
        public List<FollowUp> followUps = new List<FollowUp>();
    }

    /// <summary>Something players talk about, and what the character has to say about it.</summary>
    [Serializable]
    public sealed class Topic
    {
        [Tooltip("The name of the topic. The built-in ones are in the Add topic menu.")]
        public string intent = "";
        [Tooltip("Optional. How the character calls this topic when it asks \"is it about the weather or the dragon?\"")]
        public string about = "";
        [Tooltip("What players say about it, one phrase per line. A new topic needs about 30. A built-in topic already knows many."), TextArea(4, 14)]
        public string phrases = "";
        public List<Line> lines = new List<Line>();
    }

    /// <summary>A character that understands what the player types and answers with lines you wrote.</summary>
    [CreateAssetMenu(fileName = "Character", menuName = "Pocket NPC/Character")]
    public sealed class Character : ScriptableObject
    {
        /// <summary>The topic for messages the character does not understand.</summary>
        public const string Unknown = "Unknown";
        /// <summary>The topic for questions and remarks about whatever the character said last, when that line has no follow-up for them.</summary>
        public const string LastLine = "LastLine";
        /// <summary>The topic for people and things that can come up at any time: "baker + who?". Its lines answer whatever the talk is about.</summary>
        public const string Knows = "Knows";
        /// <summary>The topic for the questions the character asks the player, one at a time, when its answer asks nothing.
        /// "And what brings you here?", with a follow-up for "*" that suits any answer.</summary>
        public const string Asks = "Asks";

        [Tooltip("Players will call the character by this name.")]
        public string characterName = "";
        [Tooltip("The language of the lines: en, pt or any other code. Phrases of every language are read.")]
        public string language = "en";

        public List<Topic> topics = new List<Topic>();

        const string EnglishAskWhich = "Is it about {a} or {b}?", PortugueseAskWhich = "É sobre {a} ou {b}?";
        const string EnglishCondolences = "I'm so sorry for your loss.", PortugueseCondolences = "Eu sinto muito pela sua perda.";
        const string EnglishHelp = "I'm only a character in a game and I can't help with this, but real people can. In the US or Canada you can call or text 988, any time, for free. " +
            "Anywhere else, findahelpline.com shows free helplines in your country. If you're in danger right now, please call your local emergency number.";
        const string PortugueseHelp = "Eu sou só um personagem de jogo e não consigo te ajudar com isso, mas tem gente que consegue. No Brasil, ligue 188 (CVV): é de graça, 24 horas, e também tem chat em cvv.org.br. " +
            "Se você estiver em perigo agora, ligue 192. Em outro país, procure em findahelpline.com.";

        [Tooltip("Asked when the message could be about two topics. {a} and {b} become the topics. The original text is said in Portuguese when the language is pt."), TextArea(1, 3)]
        public string askWhich = EnglishAskWhich;
        [Tooltip("Said when the player tells that a person or a pet died. Never a joke. The original text is said in Portuguese when the language is pt."), TextArea(1, 3)]
        public string condolences = EnglishCondolences;
        [Tooltip("Shown when the player may be talking about hurting themselves. Say where to find real help, out of character. The original text is said in Portuguese when the language is pt, with the helpline of Brazil. For any other language, write your own."), TextArea(3, 8)]
        public string help = EnglishHelp;

        /// <summary>What the player reads. Your own text, or the original one in the character's language.</summary>
        public string AskWhich => InLanguage(askWhich, EnglishAskWhich, PortugueseAskWhich);
        public string Condolences => InLanguage(string.IsNullOrWhiteSpace(condolences) ? EnglishCondolences : condolences, EnglishCondolences, PortugueseCondolences);
        public string Help => InLanguage(string.IsNullOrWhiteSpace(help) ? EnglishHelp : help, EnglishHelp, PortugueseHelp); // never empty

        string InLanguage(string text, string english, string portuguese) =>
            text == english && IsPortuguese ? portuguese : text;

        internal bool IsPortuguese => (language ?? "").Trim().StartsWith("pt", StringComparison.OrdinalIgnoreCase);

        [Tooltip("How sure the model must be to answer, from 0 to 1. Higher: fewer wrong answers and more \"I don't understand\". 0 uses the value that came with the model (0.13)."), Range(0, 1)]
        public float sureEnough = 0;
        [Tooltip("How much a message leans towards the topic of the last line. 1 turns it off."), Range(1, 6)]
        public float staysOnTopic = 3;

        [Tooltip("The trained model. The Train button fills it in.")]
        public TextAsset model;
        /// <summary>Only read for models made before 0.2.0. Newer ones carry the names of their own topics.</summary>
        [HideInInspector] public string[] intents = Array.Empty<string>();
        [HideInInspector] public string trainedOn = "";

        /// <summary>The topic with this name, or null.</summary>
        public Topic Find(string intent) => topics.Find(t => t.intent == intent);

        /// <summary>One reader can serve every character that shares a model.</summary>
        public WordReader CreateReader()
        {
            if (model == null) throw new InvalidOperationException($"The character {name} has no model. Open Window > Pocket NPC and press Train.");
            return new WordReader(model.bytes, intents);
        }

        /// <summary>The phrases of the package talk to a character called Lume, so this character's name is read as hers.</summary>
        internal string NameAsLume(string message)
        {
            if (string.IsNullOrWhiteSpace(characterName)) return message;
            string name = characterName.Trim(), pattern = @"\b" + Regex.Escape(name) + @"\b";
            // "Will you help me?" is not about a character called Will, but "hi Will" and "Will, help me" are.
            if (Array.IndexOf(AlsoWords, name.ToLowerInvariant()) >= 0) pattern = @"(?<!\b(?:an?|the|my|your|his|her|their|this|that|no|good|free|i|you|he|she|it|we|they|in|on|o|um|uma|meu|minha|seu|sua|de|da|do|na|no|em) )" + pattern + @"(?=\s*(?:[,.!?;:]|$))";
            return Regex.Replace(message, pattern, "lume", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        /// <summary>"Hey Mira, how much is a room?" without the call at the start or at the end. Null when there is none, or nothing else.</summary>
        internal string WithoutName(string message)
        {
            if (string.IsNullOrWhiteSpace(characterName)) return null;
            string name = Regex.Escape(characterName.Trim());
            string rest = Regex.Replace(message, @"^\s*(?:(?:hey|hi|hello|yo|oh|so|and|ok|okay|please|ei|oi|ola|olá|e|ah|então|entao|ô|ó|o|valeu)[ ,]+)?" + name + @"\s*[,!.:]\s*(?=\S)|\s*,\s*" + name + @"(?=\s*[.!?]*\s*$)", "", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return rest == message || Rules.Plain(rest).Length == 0 ? null : rest;
        }

        /// <summary>Names that are also everyday words, in English or Portuguese.</summary>
        [NoAutoStaticsCleanup]
        static readonly string[] AlsoWords = ("will|may|mark|bill|hope|rose|grace|faith|joy|dawn|summer|autumn|april|june|august|art|jack|rich|frank|hunter|chase|angel|sunny|sky|star|rusty|" +
            "melody|harmony|destiny|major|king|prince|duke|baker|smith|cook|iris|ruby|pearl|amber|crystal|ivy|lily|daisy|ash|clay|river|storm|raven|robin|jay|rob|pat|drew|don|sue|gene|dean|chip|" +
            "rosa|luz|sol|lua|estrela|mar|flor|clara|branca|bela|linda|serena|vitoria|vitória|gloria|glória|esperança|pilar|leão|lobo|pedra|rocha|dourado|preto|branco|bento|franco|justo|felicidade|aurora").Split('|');

#if UNITY_EDITOR
        /// <summary>A new character starts with the topics that come up in almost every talk, waiting for lines.</summary>
        void Reset()
        {
            foreach (string intent in new[] { Unknown, "Greeting", "Goodbye", "Thanks", "Agree", "Refuse", "Reaction", "Identity", "Feelings", "AboutMe", "Compliment", "Insult" })
                topics.Add(new Topic { intent = intent, lines = { new Line() } });
            topics.Add(new Topic { intent = LastLine, lines = LastLineQuestions() });
            UseBuiltInModel();
        }

        /// <summary>Empty lines for the questions players ask most about whatever they have just heard.</summary>
        public static List<Line> LastLineQuestions() =>
            new List<string> { "why?", "who?", "where?", "when?", "how?", "how much?", "what?", "really?", "what do you mean?", "is it?", "don't worry...", "it's a deal...", "I'll help you...", "you are funny...", "" }.ConvertAll(when => new Line { when = when });

        /// <summary>Back to the model that comes with the package, which knows only the built-in topics.</summary>
        public void UseBuiltInModel()
        {
            const string folder = "Packages/com.aluisiodev.pocket-npc/Runtime/Model/";
            var info = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "intents.json");
            if (info == null) return;
            var data = JsonUtility.FromJson<ModelInfo>(info.text);
            model = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "model.bytes");
            intents = data.intents;
            trainedOn = "";
        }

        [Serializable] sealed class ModelInfo { public string[] intents = null; }
#endif
    }
}
