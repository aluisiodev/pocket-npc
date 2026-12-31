using System;
using System.Collections.Generic;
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
            @"(kill|killing) myself|(end|take|ending|taking) my (own )?life(?! insurance)|(?<!you )(want to|wanna) (die|hurt myself|cut myself)|" +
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
        // The same without the word "died": "minha irmã partiu ontem", "my dog didn't make it". Goes after Mourning.
        const string MourningSoftly =
            @"|\b(?:my|our|meus?|minhas?|noss[oa]s?) (?:\w+ ){0,2}?{who} (?:(?:just|already|recently|sadly|finally|is|was|has|ja|tambem|infelizmente|finalmente|que|who|acabou|ta|esta|foi|isnt|not|no|nao) ){0,3}(?:" +
            @"passed (?:on (?:(?:mon|tues|wednes|thurs|fri|satur|sun)day|christmas|new years|thanksgiving|easter)\b(?! (?:\w*unch|dinner|school|mass|night|his|her))|(?:about |almost |over )?(?:a |an )?(?:couple of |couple |few |\w+ )?(?:days?|weeks?|months?|years?) ago|in (?:january|february|march|april|may|june|july|august|september|october|november|december|\d{4})|when i was|before i (?:was|could|got)|from (?:cancer|covid|\w+ cancer|an? )|peacefully|so suddenly|suddenly)" + // passed on sunday, passed from cancer
            @"|(?:didnt|did not|couldnt) (?:make it(?! (?:to(?! the hospital)|into|past|in time|on time|home|back|work|here|there|this|last|today|tonight|yesterday|for|up|on|at|out of|because|cause|again|either|easy|look|through (?:the|this|that) (?:level|round|raid|game|movie))\b)|pull through|survive(?:$| (?:it|and)\b| (?:the|his|her|their|a) (?:\w+ )?(?:surgery|operation|crash|accident|cancer|stroke|treatment|chemo|infection|illness|birth|attack|fire|trip|fall|night|winter)\b))" + // didn't make it, didn't survive
            @"|lost (?:his|her|their) (?:(?:long |brave )?(?:battle|fight) (?:with|to|against) (?:\w+ )?(?:cancer|illness|disease|covid|addiction|depression|leukemia|als|alzheimers|dementia|it$)|life(?! (?:savings|insurance|bar|points|in (?:the|this|that|a) (?:game|level|match|first)|on level)))" + // lost her battle with cancer, lost his life
            @"|killed (?:in (?:a|an|the) (?:\w+ )?(?:accident|crash|shooting|fire|war|attack|robbery|explosion)|by (?:a|an|the) (?:\w+ )?(?:driver|car|truck|bus|train|drunk|cop|robber))\b" + // was killed by a drunk driver
            @"|with us (?:any ?more|any longer)|longer with us|with (?:god|jesus|the lord|the angels)\b|in heaven(?! (?:when|whenever|every|right now|eating|because|with (?:this|these|that|his|her)))|crossed the rainbow bridge|got (?:his|her|their) wings" + // in heaven, crossed the rainbow bridge
            @"|partiu(?: num acidente\b| em um acidente\b|$| (?:ontem|hoje|(?:muito |tao |bem )?(?:cedo|nov[oa]|novinh[oa]|jovem)|de repente|sem se despedir|dess[ae]|dest[ae]|(?:faz|tem|ha) \w+|(?:ess|ness|n)[ea] (?:semana|mes|ano|manha|noite|madrugada)|semana passada|mes passado|ano passado|em (?:janeiro|fevereiro|marco|abril|maio|junho|julho|agosto|setembro|outubro|novembro|dezembro|\d{4})|e (?:eu|a gente)|quando eu|antes de)\b(?! (?:de (?:onibus|carro|aviao|trem|moto|viagem)|(?:pra|para|pro)(?! melhor| outra))))" + // partiu ontem, partiu dessa pra melhor. Not: partiu pra cima, partiu o bolo
            @"|nao resistiu(?:$| (?:ontem|hoje|e (?:eu|a gente|morreu|faleceu|partiu|se foi|nos deixou)|(?:a|ao|aos) (?:\w+ )?(?:ferimentos?|cancer|tratamento|infarto|avc|parto|covid|virus|acidente|doenca|cirurgia|operacao|infeccao|pneumonia|queda|idade|tumor)|eu|a gente|to|estou|nem|foi|faz|tem|ha)\b)" + // nao resistiu, nao resistiu a cirurgia. Not: nao resistiu ao bolo
            @"|descansou(?:$| (?:(?:ontem|hoje)(?! (?:porque|pra|para|o dia|a tarde|bastante|bem|um|no|na)\b)|em paz|(?:n[ao]|n?ess[ae]) (?:madrugada|manha|noite)|de vez|(?:\w+ ){0,5}(?:sofr\w+|cancer|doenca))\b)" + // descansou ontem. Not: descansou o dia todo
            @"|vir(?:ou|aram) (?:um |uma )?(?:estrelinhas?|(?:anjinh[oa]s?|anjos?)(?! (?:de|da|do|pra|para|n[ao] (?!ceu)))|estrela (?:no|la no) ceu|estrela$)|(?:morar |para |pra |junto )?(?:com|de) (?:deus|papai do ceu)|(?:pro|para o) ceu\b(?! (?:de|quando (?!eu (?:tinha|era))|com ess[ea]))|mais (?:entre nos|com a gente(?! n[ao] ))|no ceu(?! (?:quando|da|de|comendo|azul|com (?!deus|jesus|os anjos|meu|minha)))" + // virou estrelinha, foi morar com Deus, ta no ceu
            @"|nos deixou(?:$| (?:ontem|hoje|cedo|semana passada|mes passado|ano passado|ness[ae]|ha|faz|em \d{4})\b(?! n[ao] ))" + // nos deixou ontem. Not: nos deixou esperando
            @"|perdeu a (?:(?:luta|batalha) (?:contra|pra|pro|para) (?:o |a |um |uma )?(?:cancer|doenca|covid|depressao|leucemia|vicio)|vida(?! (?:n[ao] (?!acidente|hospital|guerra|transito|estrada|rua|mar|enchente|pandemia)|extra)))\b" + // perdeu a luta contra o cancer, perdeu a vida
            @")" +
            @"|\b(?:my|our) (?:\w+ ){0,2}?{who}s? (?:funeral|wake|ashes|memorial service)\b|\b(?:velorio|enterro|cremacao|cinzas|missa de setimo dia) d[oae] (?:meu|minha|noss[oa]) (?:\w+ )?{who}\b" + // grandpa's funeral, velorio do meu avo
            @"|\b(?:lost|losing) (?:him|her|them|my (?:\w+ )?{who}) (?:to (?:\w+ )?(?:cancer|covid|illness|suicide|leukemia|addiction|overdose)|in (?:a|an) (?:\w+ )?(?:accident|crash|fire))\b|\bperd(?:i|emos|eu) (?:ele|ela|(?:o |a )?(?:meu |minha )?{who}) (?:(?:num|em um|n[oa]|pr[oa]|para [oa]) )(?:acidente|cancer|covid|incendio|doenca|parto|depressao)\b|\b(?:cancer|covid|leukemia|alzheimers|aids|leucemia|infarto|avc) (?:took|killed|claimed|levou|matou) (?:o |a )?(?:my|our|meu|minha|noss[oa]) (?:\w+ )?{who}\b"; // lost her to cancer, perdi ele num acidente
        const string PutToRest =
            @"|\b(?:say goodbye to|sacrificar|eutanasiar) (?:a |o )?(?:my|our|meu|minha|noss[oa]) (?:\w+ )?{who}(?! (?:at the airport|at school))\b"; // a pet at the vet
        const string LostPregnancy =
            @"\b(?:i|we|she|{who}) (?:\w+ )?(?:(?:had|have had|having|suffered|went through) (?:a|an|another|two|three|my|our) (?:\w+ )?(?:miscarriages?|stillbirth)(?! of)|miscarried)\b|\b(?:my|our) miscarriages?\b|\b(?:since|after) the miscarriage\b|\b(?:meu|depois do|desde o) aborto\b|\bstillborn\b|\blost (?:the|my|our) (?:baby|pregnancy)\b(?! (?:weight|fat|monitor|shower|photos?|teeth|tooth|name|bottle|blanket|fever))|\b(?:tive|teve|tivemos|sofri|sofreu|sofremos) (?:um |outro )?aborto\b|\bperd(?:i|eu|emos) (?:o |a |meu |minha |noss[oa] )?(?:nenem|gravidez|gestacao)\b"; // a pregnancy that ended. Not: miscarriage of justice, the baby weight
        const string People =
            @"(?:grand(?:pa|ma|father|mother|parents?|son|daughter)|step(?:dad|father|mom|mother|brother|sister|son|daughter)|neighbou?r|roommate|classmate|coworker|colleague|teacher|partner|granny|nana|mom|mum|mother|dad|father|parents?|brother|sister|son|daughter|baby|uncle|aunt|cousin|nephew|niece|wife|husband|boyfriend|girlfriend|friend|" +
            @"avos?|vos?|vovos?|mae|pai|pais|irmaos?|irmas?|filh[oa]s?|ti[oa]s?|prim[oa]s?|esposa|marido|namorad[oa]|amig[oa]s?|sogr[oa]|padrasto|madrasta|sobrinh[oa]|bebe|avozinh[oa]|vizinh[oa]|colega|professora?|cunhad[oa]|net[oa]|padrinho|madrinha)";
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
        static Regex LossOf(string who, string searching, string more) =>
            new Regex((Mourning + MourningSoftly + more).Replace("{who}", who).Replace("{searching}", searching).Replace("{notLost}", NotLost), Options);
        // The player lost someone to suicide. Words like "movie" only rule out "he" and "she": for family and friends, when in doubt, help.
        const string Fiction =
            @"story|movie|film|game|book|show|series|episode|anime|season|boss|villain|character|filme|jogo|livro|serie|episodio|novela|temporada|vilao|vila|personagem|historia";
        static readonly Regex LostToSuicide = new Regex(
            @"^(?:.*\b(?:my|our|meus?|minhas?|noss[oa]s?) (?:\w+ ){0,3}?" + People + @"|(?!.*\b(?:" + Fiction + @")\b)(?:yesterday |today |ontem |hoje )?(?:he|she|ele|ela)) (?:\w+ ){0,3}?" +
            @"(?:(?:killed|hanged|hung|shot) (?:himself|herself|themselves)|(?:ended|took|taken) (?:his|her|their) own life|se matou|se mataram|se enforcou|se suicidou|tirou a propria vida)\b(?! (?:in the foot|laughing|trying|de|pra|para)\b)", Options);
        static readonly Regex PersonDied = LossOf(People, SearchingPerson, "|" + LostPregnancy), PetDied = LossOf(Animals, SearchingPet, PutToRest);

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

        // The kinds of question. Each reads a plain sentence in English or Portuguese.
        [NoAutoStaticsCleanup]
        static readonly (string kind, Regex words)[] Questions =
        {
            ("mean", new Regex(@"\b(what do you mean|what does (that|it|this) mean|como assim|o que (isso )?quer dizer|quer dizer o que|(dont|didnt|do not|did not) (get|understand|follow)( it| that| you)?$|nao entendi|entendi nada|(ta|esta|tava) falando (de|do) que|what are you (talking|on) about|(faz|fez) sentido|(makes?|made) (no|any) sense|doesnt make sense)\b", Options)),
            ("name", new Regex(@"\b(whats (his|her|its|their|the|your) name|what (is|was|were|are) (his|her|its|their|the|your) names?|(his|her|its) name|(qual|como) (e |era |eh )?(o )?(seu |teu )?nome|nome del[ea]s?|como (el[ea]|voce|vc|isso) (se )?chama(va)?|como se chama(va)?|name)\b", Options)),
            ("why", new Regex(@"\b(why|how come|what for|por ?que|pq|pra que|para que)\b", Options)),
            ("who", new Regex(@"\b(who|whos|whose|whom|quem|qm)\b", Options)),
            ("where", new Regex(@"\b(where|wheres|onde|aonde|cade|de onde)\b", Options)),
            ("when", new Regex(@"\b(when|whens|what time|quando|qnd|que horas|que dia)\b", Options)),
            ("much", new Regex(@"\b(how (much|many|long|old|big|far|often|tall)|quant[oa]s?|faz (muito )?tempo|qto|qual o tamanho)\b|^much$", Options)),
            ("how", new Regex(@"\b(how(?! (much|many|long|old|big|far|often|tall|come)\b)|(?<!\btao )como(?! assim\b))\b", Options)),
            ("really", new Regex(@"^((oh |ah |wait |nossa |ue |eita )?(really|seriously|for real|serious|are you serious|are you sure|you sure|is that true|is it true|no way|serio|e serio|e mesmo|eh mesmo|mesmo|jura|de verdade|e verdade|verdade|certeza|tem certeza|ta falando serio|ta de brincadeira|ta brincando|are you kidding|youre kidding|you kidding|sem brincadeira)( me| mesmo| isso| man| dude| cara| mano)?)$|" +
                @"^(e |mas |but |and )?(are you sure|you sure|is it true|tem certeza|certeza|serio|jura|e verdade|really) (that|que|de que|about|its|it was|it is|e|eh|it|he|she|you) ", Options)),
            ("what", new Regex(@"\b(what|whats|which|o que|oq|qual|quais)\b|^((e|and|mas|but) )?que\b|\bque$", Options)),
        };
        static readonly Regex Not = new Regex(@"\b(nao|nem|nunca|nn|not|never|dont|doesnt|didnt|cant|cannot|wont|isnt|arent|wasnt|wouldnt|no)\b", Options);
        // Not every "won't": "my laptop won't turn on" and "I won't leave you" turn nothing down.
        static readonly Regex NotWanting = new Regex(@"\b(?:do not|don'?t|don\u2019t|didn'?t|not|n[ãa]o|nn?|nem) (?<want>want|need|wanna|giving|quero|queria|preciso|precisa|precisava|dou|" +
            @"(?:going to|gonna)(?= (?:give|pay|buy)\b)|vou(?= (?:te |lhe )?(?:dar|pagar|querer|comprar|devolver)\b))\b|\b(?<want>wo)n['\u2019]?t(?= (?:give|pay|buy)\b)", Options | RegexOptions.IgnoreCase);
        static readonly Regex Asking = new Regex(@"^((e|and|mas|but|so|entao|ta|ok|tipo|wait) )*(why|how|what|whats|who|whos|whose|where|wheres|when|which|do|does|did|is|are|was|were|can|could|will|would|have|has|" +
            @"por ?que|pq|como|o que|oq|quem|onde|cade|quando|qual|quais|quant[oa]s?|sera que|sera|que tipo|que tal)\b", Options);
        static readonly Regex Hello = new Regex(@"^\s*(?:hey|hi|hello|yo|good (?:morning|afternoon|evening)|evening|oi+e?|ol[áa]|opa|e a[ií]|bom dia|boa tarde|boa noite)(?: there)?(?:,? lume)?(?:\s*,\s*|\s+)(?=\S+ \S)", Options | RegexOptions.IgnoreCase);
        static readonly Regex Ending = new Regex(@"(?<=[.!?\u2026\n;])\s+|\s+(?=(?:mas|but)\s)|(?<=,)\s*(?=(?:e|and|so|entao|então|i|eu|quero|what|where|who|how|why|o que|onde|quem|quanto|como|por que)\s)", Options | RegexOptions.IgnoreCase);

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

        /// <summary>The kind of question of a plain sentence: "why", "who", "where", "when", "much", "how", "what", "name", "really" (are you sure?),
        /// "mean" (what do you mean?), or "is" for any other. Null when it asks nothing.</summary>
        public static string Question(string plain, bool questionMark)
        {
            if (plain == "ue" || plain == "hein" || plain == "huh") return "mean";
            var found = Questions.FirstOrDefault(q => q.words.IsMatch(plain)).kind;
            if (found == "mean" || found == "really") return found;
            if (!questionMark && !Asking.IsMatch(plain)) return null;
            return found ?? "is";
        }

        /// <summary>"I don't want a room": the sentence has a "not" in it.</summary>
        public static bool SaysNot(string plain) => Not.IsMatch(plain);

        /// <summary>"I don't want a room" becomes "I want a room". Null when the message does not turn anything down.</summary>
        public static string WithoutNotWanting(string message)
        {
            string without = NotWanting.Replace(message, m => m.Groups["want"].Value == "wo" ? "will" : m.Groups["want"].Value);
            return without == message ? null : without;
        }

        /// <summary>The sentences of a message, each with its own mark at the end. "Four coins? That's a lot. Do you have a cheaper one?" has three.
        /// A greeting at the start is one too: "hi lume what do you eat".</summary>
        public static List<string> Sentences(string message) =>
            Ending.Split(Hello.Replace(message ?? "", m => m.Value.TrimEnd(' ', ',') + "\n ", 1)).Select(s => s.Trim(' ', ',', '\n', '\r', '\t')).Where(s => Plain(s).Length > 0).ToList();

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
