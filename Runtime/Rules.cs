using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Unity.Scripting.LifecycleManagement;

namespace PocketNpc
{
    /// <summary>What a rule reads better than the model: someone in danger, a loss, a plain yes or no, a message made of smileys.</summary>
    public static class Rules
    {
        const RegexOptions Options = RegexOptions.CultureInvariant;

        static readonly Regex Crisis = new Regex(
            @"\b((quero|queria|vou|penso em|pensei em|pensando em|vontade de) (me matar|me cortar|me machucar)|(quero|queria|penso em|vontade de) morrer|suicid(?!a squad|e squad)\w*|" +
            @"(tirar|acabar com|dar fim n?a) (a )?(minha )?(propria )?vida|nao quero mais viver|queria estar mort[oa]|" +
            @"(kill|killing) myself|(end|take|ending|taking) my (own )?life|(?<!you )(want to|wanna) (die|hurt myself|cut myself)|" +
            @"(hurting|cutting) myself|(cut|cutting) my (arms?|wrists?|thighs?)|cort(o|ei|ar|ando) (o meu |os meus |meus? |os? )?(bracos?|pulsos?)|wish i (was|were) dead|better off dead|self harm|(?<!\d )kms)\b(?! (de|from|of) )(?! laughing)", Options);

        // {who} is a person or an animal.
        const string Mourning =
            @"\b(?:my|our|meus?|minhas?|noss[oa]s?) (?:\w+ ){0,3}?{who} (?:(?:just|is|are|was|were|has|have|both|already|recently|suddenly|sadly|now|he|she|it|they|ja|tambem|infelizmente|ele|ela) ){0,3}" +
            @"(?:died|dead|passed away|morreu|morreram|faleceu|faleceram)\b" +
            @"(?! (?:of|de) (?:laugh\w*|shame|embarrassment|boredom|cringe|rir|rindo|sono|fome|vergonha|medo|susto|tedio|raiva|inveja|calor|frio|cansaco|saudades?|amores|ciumes?)\b)" +
            @"(?! (?:tired|asleep|serious|laughing|inside|in the game|on level|no jogo|na fase|por dentro)\b)" +
            @"|\b(?:lost|buried|perdi|perdemos|enterrei|enterramos) (?:my|our|o |a |meu|minha|nosso|nossa) ?(?:\w+ ){0,2}?{who}\b" +
            @"|\bput (?:my|our|the) (?:\w+ )?{who} (?:down|to sleep)\b";
        const string People =
            @"(?:grand(?:pa|ma|father|mother|parents?)|granny|nana|mom|mum|mother|dad|father|parents?|brother|sister|son|daughter|baby|uncle|aunt|cousin|nephew|niece|wife|husband|boyfriend|girlfriend|friend|" +
            @"avos?|vos?|vovos?|mae|pai|pais|irmaos?|irmas?|filh[oa]s?|ti[oa]s?|prim[oa]s?|esposa|marido|namorad[oa]|amig[oa]s?|sogr[oa]|padrasto|madrasta|sobrinh[oa]|bebe)";
        const string Animals =
            @"(?:dog|doggo|puppy|cat|kitty|kitten|fish|goldfish|hamster|bird|parrot|rabbit|bunny|turtle|horse|guinea pig|pet|" +
            @"cachorr\w+|gat[oa]s?|gatinh[oa]s?|peix\w+|passar\w+|papagaio|coelh[oa]|tartaruga|calopsita|cavalo|bichinh[oa])";
        static readonly Regex Died = new Regex(Mourning.Replace("{who}", "(?:" + People + "|" + Animals + ")"), Options);

        static readonly Regex Rude = new Regex(
            @"\b(hitler|adolf|nazi\w*|nigg\w*|fag\w*|retard\w*|cunt\w*|dicks?|cocks?|puss(?:y|ies)|bitch\w*|fuck\w*|shit\w*|whores?|sluts?|rap(?:e|ist)\w*|" +
            @"porn\w*|sex\w*|nudes?|put[ao]s?|bucet\w*|caralh\w*|porra|cuz\w*|merda|pirocas?|viad\w*|macacos?|estupr\w*|pedo\w*|fod\w*|fud\w*|cu|cacete|arrombad\w*|" +
            @"bosta|crap\w*|damn\w*|\w*asses|\w*ass|asshole\w*|bastard\w*|wank\w*|twat\w*)\b", Options);

        static readonly Regex PointingWord = new Regex(@"\b(it|its|he|him|his|she|her|they|them|their|that one|ele|ela|eles|elas|dele|dela|deles|delas|nele|nela|disso|nisso)\b", Options);

        [NoAutoStaticsCleanup]
        static readonly (string answer, string[] words)[] ShortAnswers =
        {
            ("Yes", "yes|y|yeah|yep|yup|sure|of course|i do|okay|ok|please do|yes please|sim|s|ss|claro|quero|aham|uhum|pode|pode ser|com certeza|sim quero".Split('|')),
            ("No", "no|n|nope|nah|never|i dont|no way|no thanks|nao|nn|nem|nunca|nao quero|nao precisa|precisa nao|no need|de jeito nenhum".Split('|')),
            ("Why", "why|why not|how come|what do you mean|porque|por que|pq|como assim|por que nao".Split('|')),
        };

        [NoAutoStaticsCleanup]
        static readonly (string intent, string smileys)[] Smileys =
        {
            ("Love", "\u2764 \u2665 💕 💖 💗 💘 💙 💚 💛 🧡 💜 🖤 🤍 🤎 💞 💓 💝 💋 😍 🥰 😘 🤗"), ("Reaction", "😂 🤣 😹 😆 😅 😄 😁"), ("Sadness", "😢 😭 😞 😔 💔 ☹ 🙁 😿 😥 😓"),
            ("Insult", "😡 🤬 🖕 😠"), ("Greeting", "👋"), ("Agree", "👍 👌 🤝"), ("Refuse", "👎"),
        };

        /// <summary>The player may be talking about hurting themselves. All rules read text that went through Plain().</summary>
        public static bool InCrisis(string plain) => Crisis.IsMatch(plain);

        /// <summary>The player says that a person or a pet died.</summary>
        public static bool SomeoneDied(string plain) => Died.IsMatch(plain);

        /// <summary>"Where is it?", "how do I kill him?": the message is about whatever was said last.</summary>
        public static bool PointsBack(string plain) => PointingWord.IsMatch(plain);

        /// <summary>Words a character should not say back.</summary>
        public static bool IsRude(string plain) => Rude.IsMatch(plain);

        /// <summary>"Yes", "No" or "Why" when the message is only that, or null. "Yesss" and "nooo" count too.</summary>
        public static string ShortAnswer(string plain) => Exactly(plain) ?? Exactly(Regex.Replace(plain, @"(.)\1+", "$1", Options));

        static string Exactly(string plain) => ShortAnswers.FirstOrDefault(a => Array.IndexOf(a.words, plain) >= 0).answer;

        /// <summary>The intent of a message made only of smileys, or null.</summary>
        public static string Smiley(string message)
        {
            if (message.Any(char.IsLetterOrDigit)) return null;
            string found = null;
            int at = int.MaxValue;
            foreach (var (intent, smileys) in Smileys)
                foreach (string smiley in smileys.Split(' '))
                {
                    int i = message.IndexOf(smiley, StringComparison.Ordinal);
                    if (i >= 0 && i < at) { at = i; found = intent; }
                }
            return found;
        }

        /// <summary>Lowercase letters and digits, without accents or punctuation.</summary>
        public static string Plain(string text)
        {
            var sb = new StringBuilder();
            foreach (char c in WordReader.NoAccents((text ?? "").ToLowerInvariant()))
            {
                if (c == '\'' || c == '\u2019') continue;
                if (char.IsLetterOrDigit(c)) sb.Append(c);
                else if (sb.Length > 0 && sb[sb.Length - 1] != ' ') sb.Append(' ');
            }
            return sb.ToString().Trim();
        }
    }
}
