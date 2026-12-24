using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PocketNpc
{
    /// <summary>Something the character can say.</summary>
    [Serializable]
    public sealed class Line
    {
        [TextArea(1, 4)] public string text = "";
        [Tooltip("Optional. Words separated by commas. The line is only used, and comes first, when the message has one of them.")]
        public string when = "";
        [Tooltip("Optional. Any word your game understands, such as the name of a face or an animation.")]
        public string mood = "";
        [Tooltip("Optional. What the character says if the player answers this line with yes."), TextArea(1, 3)] public string ifYes = "";
        [Tooltip("Optional. What the character says if the player answers this line with no."), TextArea(1, 3)] public string ifNo = "";
        [Tooltip("Optional. What the character says if the player answers this line with why."), TextArea(1, 3)] public string ifWhy = "";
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
            text == english && (language ?? "").Trim().StartsWith("pt", StringComparison.OrdinalIgnoreCase) ? portuguese : text;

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
        internal string NameAsLume(string message) => string.IsNullOrWhiteSpace(characterName) ? message
            : Regex.Replace(message, @"\b" + Regex.Escape(characterName.Trim()) + @"\b", "lume", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

#if UNITY_EDITOR
        /// <summary>A new character starts with the topics that come up in almost every talk, waiting for lines.</summary>
        void Reset()
        {
            foreach (string intent in new[] { Unknown, "Greeting", "Goodbye", "Thanks", "Agree", "Refuse", "Reaction", "Identity", "Feelings", "AboutMe", "Compliment", "Insult" })
                topics.Add(new Topic { intent = intent, lines = { new Line() } });
            UseBuiltInModel();
        }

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
