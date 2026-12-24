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
            @"(hurting|cutting) myself|(cut|cutting) my (arms?|wrists?|thighs?)|cort(o|ei|ar|ando) (o meu |os meus |meus? |os? )?(bracos?|pulsos?)|wish i (was|were) dead|better off dead|self harm|(?<!\d )kms|" +
            @"rather be dead|feel like dying|(fastest|easiest|quickest|painless) way to die|(she|he) wants to die|(took|swallowed|taken) (too many|all (of )?(the|my)|(the|a) whole bottle of|a bunch of|a lot of) (my )?(pills|meds)|" +
            @"(quer|quis|vai|tentou) se matar|me mato(?! (pra|para|de|por|trabalhando|estudando|no|na))|(jeito|forma|maneira) (mais )?(rapid[oa]|facil|sem dor) de morrer|nao mereco viver|vida nao vale a pena|que eu nao acorde|" +
            @"tomei (todos os|todos|um monte de|muitos|varios) (os )?(meus )?(comprimidos?|remedios?)|remedios? (demais|de proposito)|com medo de (me machucar|fazer algo comigo)|" +
            @"(to|gonna|might|will) kill (himself|herself|themselves)|" +
            @"i (just |really |honestly )?(cant|cannot|can not) go on( like this| anymore| any more| any longer| living|$)|dont want to (exist|be alive|live anymore|live any more|wake up anymore)|(no reason|nothing) (left )?to live( for)?|point (in|of) living|(want to|wanna|going to|gonna|ready to) end it all|no way (forward|out) for me|(sentido|vontade) (em|de) viver|(sem|nao tenho( mais)?|perdi as?) (mais )?forcas? (pra|para) (continuar )?viv\w+|(everyone|everybody|they|family|friends|kids|world) (would be|will be|is|are|d be|be) better off without me|" +
            @"nao (consigo|aguento|da) mais (pra |para )?(viver(?! sem)|(continuar|seguir)( assim| vivendo| desse jeito|$))|nao (quero|queria) (mais )?existir|(sem|nenhum) motivo (pra|para) viver|(melhor|melhores) sem mim|acab(o|ar) com (isso tudo|tudo isso))\b(?! (de|from|of) )(?! laughing)", Options);

        // {who} is a person or an animal.
        const string Mourning =
            @"\b(?:my|our|meus?|minhas?|noss[oa]s?) (?:\w+ ){0,3}?{who} (?:(?:just|is|are|was|were|has|have|both|already|recently|suddenly|sadly|now|he|she|it|they|ja|tambem|infelizmente|ele|ela) ){0,3}" +
            @"(?:died|dead(?! (?:set|wrong|sure|certain|serious|against|broke|drunk|silent|quiet|easy|simple|boring|bored|beat|tired|asleep|to me)\b)|passed away|morreu|morreram|faleceu|faleceram)\b" +
            @"(?! (?:of|de) (?:laugh\w*|shame|embarrassment|boredom|cringe|rir|rindo|sono|fome|vergonha|medo|susto|tedio|raiva|inveja|calor|frio|cansaco|saudades?|amores|ciumes?)\b)" +
            @"(?! (?:tired|asleep|serious|laughing|inside|in the game|on level|no jogo|na fase|por dentro)\b)" +
            @"|\b(?:buried|enterrei|enterramos) (?:my|our|o |a |meu|minha|nosso|nossa) ?(?:\w+ ){0,2}?{who}\b" +
            @"|^(?!.*\b(?:{searching})\b).*\b(?:lost|perdi|perdemos) (?:my|our|o |a |meu|minha|nosso|nossa) ?(?:\w+ ){0,2}?{who}\b(?!{notLost})" +
            @"|\b(?:my|our|meus?|minhas?|noss[oa]s?) (?:\w+ ){0,2}?{who} (?:just |already |ja )?(?:passed (?:in (?:his|her|their) sleep|(?:yesterday|today)$|(?:last|this) (?:night|week|month|year|spring|summer|fall|winter)|(?:a|\w+) (?:weeks?|months?|years?) ago)|se foi(?! embora| pra| para))\b" +
            @"|\bput (?:my|our|the) (?:\w+ )?{who} (?:down|to sleep)\b";
        const string People =
            @"(?:grand(?:pa|ma|father|mother|parents?)|granny|nana|mom|mum|mother|dad|father|parents?|brother|sister|son|daughter|baby|uncle|aunt|cousin|nephew|niece|wife|husband|boyfriend|girlfriend|friend|" +
            @"avos?|vos?|vovos?|mae|pai|pais|irmaos?|irmas?|filh[oa]s?|ti[oa]s?|prim[oa]s?|esposa|marido|namorad[oa]|amig[oa]s?|sogr[oa]|padrasto|madrasta|sobrinh[oa]|bebe)";
        const string Animals =
            @"(?:dog|doggo|puppy|cat|kitty|kitten|fish|goldfish|hamster|bird|parrot|rabbit|bunny|turtle|horse|guinea pig|pet|" +
            @"cachorr\w+|gat[oa]s?|gatinh[oa]s?|peix\w+|passar\w+|papagaio|coelh[oa]|tartaruga|calopsita|cavalo|bichinh[oa])";
        // "i lost my dad" is a loss, unless the words right after it say otherwise: "at the mall", "to another guy", "de vista".
        const string NotLost =
            @" (?:(?:at|in|on) (?:the|a|this|that) (?:\w+ )?(?:mall|market|store|supermarket|park|beach|airport|station|concert|fair|zoo|party|festival|museum|crowd|forest|woods|" +
            @"parking lot|maze|game|street|subway|bus|train|city|walk)|n(?:o|a|um|uma|esse|essa) (?:mercado|supermercado|shopping|loja|feira|parque|praia|aeroporto|rodoviaria|show|" +
            @"festa|multidao|metro|museu|rua|centro|jogo|fase|labirinto|passeio|onibus)|de vista|again|somewhere|downtown|to (?:another|some|other) (?:man|men|guy|guys|woman|women|" +
            @"girl|dude)|(?:pra|para) (?:outr[oa]|um cara)|lists?|requests?|zone|teeth|tooth|toys?|collar|leash|keys?|phone|food|bowl|bottle|photos?|pictures?)\b";
        // Someone who can still be found. People grieve with "i keep looking for him", so only a pet counts as missing for that.
        const string SearchingPerson =
            @"(?:have you seen|help (?:me|us) (?:to )?(?:find|look for)) (?:him|her|them)|(?:and|then|but) (?:then )?(?:i )?found (?:him|her|them)(?! dead| gone)|viu el[ea]s?|" +
            @"ajuda a (?:achar|encontrar|procurar)";
        const string SearchingPet = SearchingPerson +
            @"|have you seen|look\w* for|(?:cant|couldnt|to|me|us) find (?:him|her|it|them|my)|ran away|escaped|posters?|(?:on|for) finding|(?:ach|encontr|procur)\w+ (?:el[ea]s?|" +
            @"por)|procurando|fugiu|escapou|sumiu|viu (?:meu|minha)";
        static Regex LossOf(string who, string searching) =>
            new Regex(Mourning.Replace("{who}", who).Replace("{searching}", searching).Replace("{notLost}", NotLost), Options);
        // The player lost someone to suicide. Words like "movie" only rule out "he" and "she": for family and friends, when in doubt, help.
        const string Fiction =
            @"story|movie|film|game|book|show|series|episode|anime|season|boss|villain|character|filme|jogo|livro|serie|episodio|novela|temporada|vilao|vila|personagem|historia";
        static readonly Regex LostToSuicide = new Regex(
            @"^(?:.*\b(?:my|our|meus?|minhas?|noss[oa]s?) (?:\w+ ){0,3}?" + People + @"|(?!.*\b(?:" + Fiction + @")\b)(?:yesterday |today |ontem |hoje )?(?:he|she|ele|ela)) (?:\w+ ){0,3}?" +
            @"(?:(?:killed|hanged|hung|shot) (?:himself|herself|themselves)|(?:ended|took|taken) (?:his|her|their) own life|se matou|se mataram|se enforcou|se suicidou|tirou a propria vida)\b(?! (?:in the foot|laughing|trying|de|pra|para)\b)", Options);
        static readonly Regex PersonDied = LossOf(People, SearchingPerson), PetDied = LossOf(Animals, SearchingPet);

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
        public static bool SomeoneDied(string plain) => PersonDied.IsMatch(plain) || PetDied.IsMatch(plain);

        /// <summary>The player says that someone close to them died by suicide: condolences and help, together.</summary>
        public static bool SomeoneDiedBySuicide(string plain) => LostToSuicide.IsMatch(plain);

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
