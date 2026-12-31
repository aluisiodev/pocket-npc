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

        static readonly Regex PointingWord = new Regex(@"\b(it|its|he|him|his|she|her|they|them|their|that one|yours|mine|ele|ela|eles|elas|dele|dela|deles|delas|nele|nela|disso|nisso|(os|as) (seus|suas))\b", Options);

        [NoAutoStaticsCleanup]
        static readonly (string answer, string[] words)[] ShortAnswers =
        {
            ("Yes", "yes|y|yeah|yep|yup|sure|of course|i do|okay|ok|please do|yes please|sim|s|ss|claro|quero|aham|uhum|pode|pode ser|com certeza|sim quero|eu quero|quero sim|i want|i want to|id like to|id love to|i would".Split('|')),
            ("No", "no|n|nope|nah|never|i dont|no way|no thanks|nao|nn|nem|nunca|nao quero|nao precisa|precisa nao|no need|de jeito nenhum".Split('|')),
            ("Why", "why|why not|how come|what do you mean|porque|por que|pq|como assim|por que nao".Split('|')),
        };

        // The kinds of question. Each reads a plain sentence in English or Portuguese.
        [NoAutoStaticsCleanup]
        static readonly (string kind, Regex words)[] Questions =
        {
            ("mean", new Regex(@"\b(what do you mean|what does (that|it|this) mean|como assim|o que (isso )?quer dizer|quer dizer o que|(dont|didnt|do not|did not) (get|understand|follow)( it| that| you)?$|nao entendi|entendi nada|(ta|esta|tava) falando (de|do) que|what are you (talking|on) about|(faz|fez) sentido|(makes?|made) (no|any) sense|doesnt make sense)\b", Options)),
            ("name", new Regex(@"\b(whats (his|her|its|their|the|your) name|what (is|was|were|are) (his|her|its|their|the|your) names?|(his|her|its) name|(qual|como) (e |era |eh )?(o )?(seu |teu )?nome|nome del[ea]s?|como (el[ea]|voce|vc|isso) (se )?chama(va)?|como se chama(va)?|name)\b", Options)),
            ("back", new Regex(@"^((and|but|so|e|mas) )*((what|how) about )?(you|u|ya|yours|yourself|voce|vc|ce|tu|(o|a) (seu|sua|teu|tua)|(no |na )?(seu|sua) caso)( mira| pip)?$", Options)),
            ("more", new Regex(@"\b((tell|teach) me (more|everything|the (rest|story|whole story)|that story|about (it|that|him|her|them|this))|go on|keep going|say more|and then( what)?$|then what|what happened (next|then|after)|(me )?cont[ae] (mais|tudo|essa|isso|ai|direito|o resto|a historia|essa historia)|me conta$|continua|fala mais|explica|explain|(o que|que) (aconteceu|houve) depois)\b|^e (ai|depois|entao)$", Options)),
            ("if", new Regex(@"\b(what if|e se|(what|whatll) (happens|would happen|will happen|happen) if|(o )?que acontece(ria)? se|and if|suppose|imagine if|imagina se)\b", Options)),
            ("most", new Regex(@"\b((whats|what is|what was|whos|who is|who was|which|tell me|qual|quem|me conta|e|and) .*(best|worst|(funni|scari|weird|strang|bigg|dumb|cool|brav|crazi|sadd|happi|hard|bold|rich|rud|longe|smalle|nic)\w*st|most \w+|melhor|pior|(coisa|historia|pessoa|hospede|lugar|dia|noite|momento|cliente|moca|cara) mais))\b", Options)),
            ("think", new Regex(@"\b(what do you think|what you think|do you think|your opinion|(o )?que (voce|vc|ce|tu) (acha|pensa)|(voce|vc|ce|tu) acha)\b", Options)),
            ("why", new Regex(@"\b(why|how come|what for|por ?que|pq|pra que|para que)\b", Options)),
            ("who", new Regex(@"\b(who|whos|whose|whom|quem|qm)\b", Options)),
            ("where", new Regex(@"\b(where|wheres|onde|aonde|cade|de onde)\b", Options)),
            ("when", new Regex(@"\b(when|whens|what time|quando|qnd|que horas|que dia)\b", Options)),
            ("much", new Regex(@"\b(how (much|many|long|old|big|far|often|tall)|quant[oa]s?|faz (muito )?tempo|qto|qual o tamanho)\b|^much$", Options)),
            ("how", new Regex(@"\b(how(?! (much|many|long|old|big|far|often|tall|come)\b)|(?<!\btao )como(?! assim\b))\b", Options)),
            ("really", new Regex(@"^((oh |ah |wait |nossa |ue |eita )?(really|seriously|for real|serious|are you serious|are you sure|you sure|is that true|is it true|no way|serio|e serio|e mesmo|eh mesmo|mesmo|jura|de verdade|e verdade|verdade|certeza|tem certeza|ta falando serio|ta de brincadeira|ta brincando|are you kidding|youre kidding|you kidding|sem brincadeira)( me| mesmo| isso| man| dude| cara| mano)?)$|" +
                @"\b(is (that|this) (true|real|for real)|(e|eh|isso e|ta) (serio|verdade)( mesmo)?( isso| que)?|for real|seriously)\b|^(e |mas |but |and )?(are you sure|you sure|is it true|tem certeza|certeza|serio|jura|e verdade|really) (that|que|de que|about|its|it was|it is|e|eh|it|he|she|you) ", Options)),
            ("what", new Regex(@"\b(what|whats|which|o que|oq|qual|quais)\b|^((e|and|mas|but) )?que\b|\bque$", Options)),
            ("ever", new Regex(@"\b(have you|did you ever|you ever|(voce|vc|ce|tu) ja|ja (foi|viu|fez|teve|pensou|tentou|comeu|conheceu|matou|brigou)|alguma vez)\b(?! (got|any|a|an|some)\b)", Options)),
            ("like", new Regex(@"\b((do|did|dont|you) (you )?(really )?(like|love|hate|enjoy|prefer)|(voce|vc|ce|tu) (gosta|curte|ama|odeia|prefere|gostava)|gosta d\w+|curte)\b(?<!would you like)", Options)),
            ("have", new Regex(@"\b((do|did) you (have|sell|serve|got)|have you got|have you (any|a|an|some)|you got( any)?|(is|are) there|any \w+ here|(voce|vc|ce|tu|voces|vcs) (tem|vende|vendem|serve)|tem|vende)\b", Options)),
            ("able", new Regex(@"\b((can|could) you|do you know how|are you able|(voce|vc|ce|tu) (sabe|consegue|pode)|sabe|consegue)\b(?! (show|teach|take|let) (me|us))", Options)),
            ("can", new Regex(@"^((so|and|ok|okay|then|well|but|please|e|mas|entao|ta|ah|oh) )*((can|could|may|should) (i|we)|(can|could|will) you (show|teach|take|let) (me|us)|let me|let us|lets|show me|take me|teach me|posso|podemos|a gente (pode|podia)|da pra|deixa eu|deixa a gente|vamos|bora|me (mostra|leva|ensina|deixa)|mostra)\b", Options)),
            ("you", new Regex(@"\b((do|did|are|were|have|can|could|would|will|wont|dont|didnt|arent|werent|cant|couldnt|havent|wouldnt|shouldnt) (you|ya|u)|(have|had) you|you (ever|really|still|like|know|have|are|were|did|do|can|got)|youre|youve|voce|vc|ce|tu)\b|^you$", Options)),
        };
        static readonly Regex Not = new Regex(@"\b(nao|nem|nunca|nn|not|never|dont|doesnt|didnt|cant|cannot|wont|isnt|arent|wasnt|wouldnt|no)\b", Options);
        // Not every "won't": "my laptop won't turn on" and "I won't leave you" turn nothing down.
        static readonly Regex NotWanting = new Regex(@"\b(?:do not|don'?t|don\u2019t|didn'?t|not|n[ãa]o|nn?|nem) (?<want>want|need|wanna|giving|quero|queria|preciso|precisa|precisava|dou|" +
            @"(?:going to|gonna)(?= (?:give|pay|buy)\b)|vou(?= (?:te |lhe )?(?:dar|pagar|querer|comprar|devolver)\b))\b|\b(?<want>wo)n['\u2019]?t(?= (?:give|pay|buy)\b)", Options | RegexOptions.IgnoreCase);
        static readonly Regex Asking = new Regex(@"^((e|and|mas|but|so|entao|ta|ok|okay|tipo|wait|pera|k{2,}|(ha){2,}h?|(rs)+|lol|lmao|ah|oh|ue|hm+|hey|ei|nossa|mira|pip|well|bom) )*(?!(when|quando) (i|we|eu|a gente|my|meu|minha) )(why|how|what|whats|who|whos|whose|where|wheres|when|which|do(?= (you|u|ya|i|we|they|the|these|those|people|your|his|her|my|any|dragons|knights|cats)\b)|does|did|is|are|was|were|can|could|will|would|have|has|" +
            @"por ?que|pq|como|o que|oq|quem|onde|cade|quando|qual|quais|quant[oa]s?|sera que|sera|que tipo|que tal)\b", Options);
        static readonly Regex Hello = new Regex(@"^\s*(?:hey|hi|hello|yo|good (?:morning|afternoon|evening)|evening|oi+e?|ol[áa]|opa|e a[ií]|bom dia|boa tarde|boa noite)(?: there)?(?:,? lume)?(?:\s*,\s*|\s+)(?=\S+ \S)", Options | RegexOptions.IgnoreCase);
        static readonly Regex Back = new Regex(@"[\s,.!]+((?:(?:and|e|but|mas) )?(?:(?:what|how) about )?(?<!\b(?:love|like|see|thank|for|than|de|em|por|que|com|amo|with|to|is|are|do|did) )(?:you|u|yours|voc[êe]|vc|tu)|e (?:a sua|o seu|a tua|o teu))\s*\?+\s*$", Options | RegexOptions.IgnoreCase);
        /// <summary>"The sea and you?" is an answer and a question.</summary>
        public static string SplitBack(string message) => Back.Replace(message ?? "", ". $1?");
        static readonly Regex Tag = new Regex(@"(?<=\S{3})\s*[,.!]\s*(?:does that count|do(?:es)? (?:it|that) work|is that ok(?:ay)?|right|you know|isn'?t it|ok(?:ay)?|n[ée]|n[ãa]o [ée]|certo|t[áa]|(?:isso )?(?:conta|vale|serve)|pode ser|sabe)\s*\?+\s*$", Options | RegexOptions.IgnoreCase);
        static readonly Regex Reported = new Regex(@"^\s*(?:(?:and|but|so|e|mas) )?(?:what if i (?:told|tell|said|say)(?: to)?(?: you)?(?: that)?|e se eu (?:te |lhe )?(?:falar|disser|dizer|contar|falasse|dissesse|contasse)(?: pra (?:voc[êe]|vc))?(?: que)?)\s+(?=\S+ \S)", Options | RegexOptions.IgnoreCase);
        static readonly Regex NoWay = new Regex(@"^\s*no way\b", Options | RegexOptions.IgnoreCase);
        static readonly Regex Hold = new Regex(@"^\s*(?:(?:oh|ah|no|but|mas) )?(?:wait|hold on|hang on|espera|pera|pera[ií]|per[aá] a[ií]|espera a[ií])(?: (?:wait|what|pera))?\s*[,.!?\u2026]+\s*(?=\S+ \S)", Options | RegexOptions.IgnoreCase);
        static readonly Regex No = new Regex(@"(?<=^|[.!?,\n] ?|\bk{2,} |\b(?:ha){2,} |\brs(?:rs)* )(?:eu )?(?!agora|ainda|por|hoje|que|n[ãa]o|quase|mais|tem|e|ou|quero)[a-zà-ú]{3,} (?:n[ãa]o|nada|nunca)(?= ?(?:$|[.!?,]|k+\b|haha|rs))", Options | RegexOptions.IgnoreCase);
        /// <summary>The same with less around it: "there's a candle, does that count?" has no question, "what if I told you I'm a king?" is about being a king, and "acredito não" is a no.</summary>
        public static string Simply(string message, bool answering)
        {
            message = Hold.Replace(Reported.Replace(Tag.Replace(message ?? "", ""), ""), "");
            return answering ? NoWay.Replace(No.Replace(message, "não", 1), "no") : message;
        }
        static readonly Regex WhyAsk = new Regex(@"^(?:(?:and|but|e|mas|ue|yes|yeah|yep|yea|no|nope|nah|sure|sometimes|maybe|a little|a bit|of course|i do|i dont|i am|im not|sim|nao|claro|tenho|sei|gosto|as vezes|talvez|um pouco|mais ou menos) ){0,2}(?:why|how come|por ?que|pq)(?: (?:do|did|are|you|u|want|wanna|need|to|know|ask|asked|asking|that|this|quer|queria|saber|ta|esta|voce|vc|ce|tu|perguntando|perguntou|pergunta|perguntar|isso|me|da))*$", Options);
        /// <summary>"Why do you want to know?", right after a question of the character.</summary>
        public static bool WhyDoYouAsk(string plain) => WhyAsk.IsMatch(plain);
        static readonly Regex NoFirst = new Regex(@"^(?:(?:hm+|ah|oh|well|bom|honestly|na verdade|actually|acho que|eu|i|i can|eu acho que) )*(?:no|nope|nah|not|never|dont|do not|didnt|cant|couldnt|wouldnt|havent|nao|nunca|jamais|nem)\b(?! (?:sure|idea|way|entendi|sei|only|so|problem|problema|worries))", Options);
        static readonly Regex Deadly = new Regex(@"\b(?:die|dying|death|dead|kill\w*|suicid\w*|hurt\w*|cut\w*|end it|morr\w*|morte|mat[ae]\w*|machuc\w*|cort\w*|acabar)\b", Options);
        /// <summary>A plain "I want to" says nothing dangerous, unless it answers a line about dying or getting hurt.</summary>
        public static bool IsHarmless(string shortAnswer, string lastLine) => shortAnswer != null && !Deadly.IsMatch(Plain(lastLine ?? ""));
        static readonly Regex YesFirst = new Regex(@"^(?:(?:hm+|ah|oh|well|bom|honestly|na verdade|actually|acho que|eu|i|i can|eu acho que|(?:ha)+|k{2,}|lol|ue|ei|hey) )*(?:yes|yeah|yep|yea|yup|sure|of course|definitely|absolutely|totally|for sure|always|i (?:do|did|am|have|would|sure)|sim|claro|com certeza|aham|uhum|sempre|logico|obvio)\b(?! (?:not|never|no|but no|nao|nunca|que nao|mas nao)\b)", Options);
        /// <summary>The answer starts with a "yes".</summary>
        public static bool SaysYes(string plain) => YesFirst.IsMatch(plain);
        static readonly Regex Somebody = new Regex(@"^(?:(?:oh|ah|aw+|wow|wait|(?:ha)+|k{2,}|lol|nossa|poxa|ue|well|and|but|so|e|mas|then|entao) )*(?:she|he|they|shes|hes|theyre|ela|ele|elas|eles)\b", Options);
        static readonly Regex AsksOfSomebody = new Regex(@"\b(?:some(?:one|body)|famil\w*|friends?|who|animal|yours|cat|people|alguem|amig\w*|quem|bicho|gente|gato|gata|sua)\b", Options);
        /// <summary>"She sounds jealous" is no answer to "do you know anything about roofs?".</summary>
        public static bool AboutSomebodyElse(string plain, string question) => Somebody.IsMatch(plain) && !AsksOfSomebody.IsMatch(question);
        static readonly Regex Unsure = new Regex(@"^(?:(?:hm+|ah|oh|well|bom|honestly|actually|sinceramente|eu|i|im) )*(?:not (?:so |really |too |quite )?sure|dont (?:really )?know|do not know|no idea|not certain|dunno|idk|nao (?:tenho certeza|sei|faco ideia|tenho ideia|lembro bem)|nem sei|sei la)\b", Options);
        static readonly Regex Comment = new Regex(@"^(?:(?:oh|aw+|wow|(?:ha){2,}|hm+|ai|nossa|poxa|ok|yeah|and|e|but|mas|well|k{2,}) )*(?:(?:thats|that is|that was|how|que|isso (?:e|foi)|coitad[oa]|tadinh[oa]|poor|such a) \S+(?: \S+){0,2}|coitad[oa]|tadinh[oa]|poor (?:thing|guy|man|girl))$", Options);
        /// <summary>"That's sad", "poor thing": what somebody says about what they have just heard.</summary>
        public static bool Comments(string plain) => Comment.IsMatch(plain);
        static readonly Regex Wants = new Regex(@"\b(?:tell me|show me|describe|me (?:diz|conta|fala|mostra|descreve)|conta mais|desenha)\b(?! (?:so|a mesma))", Options);
        /// <summary>"Tell me something nobody forgets about them" waits for an answer, like a question.</summary>
        public static bool WantsToHear(string plain) => Wants.IsMatch(plain);
        /// <summary>"I don't know" is neither yes nor no.</summary>
        public static bool IsUnsure(string plain) => Unsure.IsMatch(plain);
        /// <summary>The answer starts with a "no".</summary>
        public static bool SaysNo(string plain) => NoFirst.IsMatch(plain);
        static readonly Regex Ending = new Regex(@"(?<=[.!?\u2026\n;]|[:=;]'?-?[()DPp/])\s+|\s+(?=(?:mas|but)\s)|(?<=,)\s*(?=(?:e|and|so|entao|então|i|eu|quero|what|where|who|how|why|o que|onde|quem|quanto|como|por que)\s)", Options | RegexOptions.IgnoreCase);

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
        /// "back" (and you?), "mean" (what do you mean?), "more" (tell me more), "can" (can I see it?, let me see), "if" (what if...), "most" (what is the best...), "think" (what do you think of...), "ever" (have you ever...), "like" (do you like...), "have" (do you have...), "able" (can you...), "you" (a yes or no question about the character), or "is" for any other. Null when it asks nothing.</summary>
        public static string Question(string plain, bool questionMark)
        {
            if (plain == "ue" || plain == "hein" || plain == "huh") return "mean";
            var found = Questions.FirstOrDefault(q => q.words.IsMatch(plain)).kind;
            if (found == "mean" || found == "really" || found == "more" || found == "can" || found == "back" && plain.IndexOf(' ') > 0) return found;
            if (!questionMark && !Asking.IsMatch(plain)) return null;
            return found ?? "is";
        }

        /// <summary>"much" and "think" are names of kinds, for the lines that wait for one.</summary>
        internal static bool IsKind(string word) => word == "is" || Questions.Any(q => q.kind == word);

        /// <summary>A key of a line that waits for this kind of question: "much?", "?", "how much" or "price".</summary>
        internal static bool AsksFor(string key, string question) => key[0] == '?' ? key == "??" || SameQuestion(question, key.Substring(1)) : key[0] != '.' && (Question(key, false) == question || question == "much" && Regex.IsMatch(key, "^(price|cost|costs|pay|worth|preco|custa|custar|pagar|vale)$"));

        /// <summary>A question of one kind is also one of the other: "do you like it?" is a yes or no question.</summary>
        public static bool SameQuestion(string asked, string wanted) => asked == wanted || wanted == "what" && (asked == "more" || asked == "most" || asked == "if" || asked == "think")
            || wanted == "you" && Array.IndexOf(AboutYou, asked) >= 0 || wanted == "is" && (asked == "you" || asked == "can" || asked == "back" || Array.IndexOf(AboutYou, asked) >= 0) || wanted == "who" && asked == "most";
        [NoAutoStaticsCleanup]
        internal static readonly string[] AboutYou = { "ever", "like", "have", "able", "back" };

        // What a sentence that asks nothing does. The first that fits.
        [NoAutoStaticsCleanup]
        static readonly (string kind, Regex words)[] Remarks =
        {
            ("calm", new Regex(Start + @"(dont worry|do not worry|no worries|relax|calm down|its ok|its okay|calma|relaxa|fica (calm|tranquil|de boa)\w*|(pode )?ficar? tranquil\w*|nao se preocup\w*|nao precisa (ter medo|se preocupar))\b", Options)),
            ("deal", new Regex(Start + @"(its a deal|deal|agreed|you have a deal|fechado|combinado|trato feito|negocio fechado|eu topo|topo)\b", Options)),
            ("promise", new Regex(Start + @"((ill|i will|i wont|i would never|id never|(eu )?(nao |nunca )?vou|(eu )?nunca ia) (\w+ ){0,2}(you|u|te|voce|vc|voces)\b|i promise|(eu )?prometo|(eu )?juro)", Options)),
            ("correct", new Regex(@"^(no|nah|nope|nao|nada disso|na verdade|actually|i mean|quer dizer) (the|it|its|that|he|she|they|hes|shes|o|a|os|as|ele|ela|eles|elas|era|foi|isso|e)\b(?= \w)", Options)),
            ("want", new Regex(Start + @"(i (just |really |only )?(want|need|would like|wanna|crave)|id like|(im|i am) looking for|(eu )?(so )?(quero|preciso|queria|gostaria)|(eu )?(to|tou|estou) (querendo|procurando|precisando))\b", Options)),
            ("hate", new Regex(Start + @"(i (really )?(hate|dislike|dont (really )?like|cant stand)|(eu )?(odeio|detesto|nao (gosto|suporto|curto)))\b", Options)),
            ("deny", new Regex(Start + @"(i (dont|didnt|never|cant|wasnt|havent|wouldnt|wont|did not|do not|cannot)|(im|i am) not|we (dont|didnt|never)|(eu )?(nao|nunca) (\w+|\w+ \w+)$|eu (nao|nunca))\b", Options)),
            ("like", new Regex(Start + @"(i (really |also )?(like|love|enjoy|adore)|(eu )?(tambem )?(gosto|amo|adoro|curto))\b", Options)),
            ("will", new Regex(Start + @"(ill|i will|(im|i am) (going|gonna)|we will|well go|(eu )?(vou|irei)|a gente vai)\b", Options)),
            ("am", new Regex(Start + @"(im|i am|i was|we are|we were|(eu )?(sou|to|tou|estou|tava|estava|fiquei)|a gente (ta|e|tava))\b", Options)),
            ("did", new Regex(Start + @"(i|we|eu|a gente) \w+|" + Start + @"\w{2,}(ei|i)\b(?<!\b(oi|ai|aqui|ali|hi|foi|sei|rei|lei|pai|mai))", Options)),
            ("my", new Regex(Start + @"(o |a |os |as )?(my|our|meu|minha|meus|minhas|nosso|nossa)\b", Options)),
            ("you", new Regex(Start + @"(you|youre|your|voce|vc|ce|tu|seu|sua)\b", Options)),
            ("give", new Regex(Start + @"(please |por favor |just |so )?(give|bring|catch|here you go|here have|hold this|taste|pega|toma|segura|experimenta|prova|cheira|pour|pass|get|sing|make|play|take|open|close|stop|look|listen|come|go|try|let|me (da|de|ve|traz|passa|faz|serve|ajuda|deixa)|traz|passa|canta|toca|faz|abre|fecha|para|olha|escuta|vem|vai|da|tenta|deixa)\b", Options)),
        };
        /// <summary>The kinds of remarks that are about what the other one has just said.</summary>
        [NoAutoStaticsCleanup]
        internal static readonly string[] Replies = { "calm", "deal", "promise", "correct" };
        const string Start = @"^(?:(?:ok|okay|well|so|and|but|oh|ah|then|yes|yeah|no|hey|hi|hm|hmm|wow|lol|haha|e|mas|entao|ta|tah|sim|nao|ai|poxa|nossa|bom|olha|kk|kkk|kkkk|ue|hoje|ontem|today|yesterday|sorry|desculpa|foi mal) )*";

        /// <summary>What a plain sentence does when it asks nothing: "want" (I want a room), "deny" (I don't snore), "calm" (don't worry), "deal" (it's a deal), "promise" (I'll protect you), "correct" (no, the dog was the good one), "like", "hate", "will" (I'll go), "am" (I'm a knight), "did" (I lost my way),
        /// "my" (my horse is tired), "you" (you are funny) or "give" (bring me a bowl). Null when it is none of them.</summary>
        public static string Remark(string plain) => Remarks.FirstOrDefault(r => r.words.IsMatch(plain)).kind;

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

        // Real words that look like a slip of another one: cheap and a cockroach, a chair and a jail, married and tired.
        [NoAutoStaticsCleanup]
        static readonly HashSet<string> Different = new HashSet<string> { "barato barata", "cadeira cadeia", "casado cansado", "casada cansada", "casado cansada", "casada cansado", "desert dessert", "contar cantar", "cheer cheers" };

        static readonly Regex Inflection = new Regex(@"(?<=.{4})(iest|est|ando|endo|indo|aram|eram|iram|amos|emos|imos|[aei]?ria|[ai]d[ao]s?|ava|avam|ing|ies|a[rm]|e[rmid]|ir|es|[aeiou]u|[aeosy])$", Options);

        /// <summary>"coin" and "coins", "quit" and "quitting", "escreveu" and "escrever", and "mountian" for "mountain". Both words are plain.</summary>
        public static bool SameWord(string a, string b)
        {
            if (a == b) return true;
            if (a.Length < 3 || b.Length < 3 || a[0] != b[0]) return false;
            if (Singular(a) == Singular(b)) return true;
            if (a.Length < 6 || b.Length < 6 || Different.Contains(Singular(a) + " " + Singular(b)) || Different.Contains(Singular(b) + " " + Singular(a))) return false;
            return Inflection.Replace(a, "") == Inflection.Replace(b, "") || OneSlip(a, b);
        }

        // Words that ask about the same thing. Those that mean something else in the other language are left out.
        const string Alike =
            "price cost costs expensive cheap pay paid charge bill fee afford|eat food meal dinner lunch supper hungry starving snack|drink thirsty beverage drinks|" +
            "sleep bed nap asleep tired rest exhausted|room bedroom lodging|dad father daddy|mom mother mum mommy|grandma grandmother granny|grandpa grandfather|" +
            "kid kids child children|married marry marriage wedding wife husband spouse single|boyfriend girlfriend lover dating|friend friends buddy pal friendship|enemy rival foe|" +
            "died dead die death buried|kill slay murder killed|scared afraid fear fears frightened scary terrified scare|angry mad furious|sad unhappy cry crying cried sadness|" +
            "happy glad cheerful happiness|funny joke jokes laugh hilarious|beautiful pretty gorgeous handsome lovely|big huge large giant enormous|small tiny little short|" +
            "old ancient age|strange weird odd bizarre strangest weirdest|smart clever wise intelligent|stupid dumb fool idiot|" +
            "steal stole stolen rob robbed thief thieves robber stealing robbery|hide hidden hiding|door gate entrance|road path route street|village town city|forest woods trees|" +
            "mountain hill peak|knight warrior soldier hero|wizard mage magician sorcerer|witch sorceress|ghost spirit haunted haunts haunt haunting phantom ghosts|monster beast creature monsters|" +
            "sword blade weapon dagger axe knife weapons|fight battle brawl duel fighting fought|gold treasure riches|coin coins money cash|work job employment working|sick ill fever|" +
            "hurt wounded injured bleeding wound injury|doctor healer medicine|rain raining rainy storm|cold freezing chilly|hot warm|noise sound sounds noises|" +
            "smell scent stink smells|burn burned burnt burning|fire flame flames|talk speak chat|story tale legend stories tales|song songs music melody|sing singing sang|" +
            "dance dancing danced|letter note|horse pony stable mare hay|dog puppy hound|cat kitty kitten|leave left gone quit|live living lives|help helping assist|teach learn lesson|" +
            "recipe ingredients|cook chef|guest guests customer customers client clients visitor visitors traveler travelers|church chapel temple|bread loaf|soup stew broth bowl|wet soaked soaking damp drenched|" +
            "beer ale mead|chair seat bench stool|coat cloak jacket|boots shoes boot shoe|roof ceiling|floor ground|bath shower|start begin beginning started|rich wealthy|" +
            "missing disappeared vanished lost|broken broke break|fix repair mend|brave courage bold bravest|lonely alone loneliness|dream dreams dreamed nightmare|" +
            "lie liar lying lies lied|trick cheat prank|tooth teeth|run escape flee|wake awake|best favorite favourite|visit visiting|tomorrow later|kitchen oven|cellar basement|" +
            "neighbor neighbors|sea ocean beach|holiday vacation|party festival celebration|baby infant newborn|magic spell enchanted magical|king majesty throne|" +
            "preco custa caro barato pagar paga valor cobra custam cobrar|comida jantar almoco fome janta refeicao comer|bebida sede beber|" +
            "dormir cama sono cochilo descansar cansado cansada dorme|quarto hospedagem|pai papai|mae mamae|avo vovo vovozinha|filho filha crianca filhos criancas|" +
            "casado casada casar casamento esposa marido solteiro solteira casou|namorado namorada namorar|amigo amiga colega amizade amigos amigas|inimigo rival inimigos|" +
            "morreu morto morta morte morrer faleceu|matar matou matei|medo assustado assustada assustador assustar susto assusta|bravo brava raiva irritado irritada zangado zangada|" +
            "triste chorar chorando tristeza chorou|feliz alegre contente felicidade|engracado engracada piada rir piadas|bonito bonita lindo linda belo bela|grande enorme gigante|" +
            "pequeno pequena pequenininho minusculo baixinho|velho velha antigo antiga idade|estranho estranha esquisito esquisita|esperto esperta inteligente|" +
            "roubar roubou roubo ladrao ladra ladroes assalto roubei rouba|esconder escondido escondida esconderijo escondeu|porta portao|estrada caminho trilha|" +
            "vila cidade aldeia cidadezinha|floresta mata bosque arvores|montanha morro|cavaleiro guerreiro soldado heroi|mago feiticeiro bruxo|" +
            "fantasma espirito assombrado assombrada fantasmas|monstro criatura fera monstros|espada arma adaga faca machado armas|briga lutar luta batalha brigar brigou lutou|" +
            "ouro tesouro|moeda moedas dinheiro grana|trabalho emprego servico trampo trabalhar|doente febre gripe|ferido machucado machucada sangrando ferida machucou|" +
            "medico curandeira remedio|chuva chovendo tempestade chove|frio gelado gelada congelando|quente calor|barulho som ruido barulhos|cheiro fedor cheirando|" +
            "queimar queimou queimado queimada queimando|conversar falar papo conversa|historia lenda conto historias causo|cancao musica musicas|cantar cantou cantando canta|" +
            "dancar danca dancando|carta bilhete|cavalo egua estabulo feno|cachorro cadela cao|gato gata gatinho gatinha|embora saiu largou|morar mora moram vive|ajuda ajudar|" +
            "ensinar ensina aprender aprendeu|receita ingredientes|cozinheiro chef|hospede hospedes cliente clientes visitante viajante fregues|igreja capela templo|" +
            "sopa ensopado caldo tigela|molhado molhada ensopada encharcado encharcada|cadeira banco assento|casaco capa jaqueta|bota botas sapato sapatos|telhado teto|chao piso|banho chuveiro|comeco comecou inicio|" +
            "sumiu desapareceu sumido|quebrou quebrado quebrada quebrar|consertar conserta arrumar conserto|coragem corajoso corajosa valente|" +
            "sozinho sozinha solidao solitario solitaria|sonho sonhou sonhar pesadelo sonha|mentira mentiroso mentirosa mentindo|enganar pegadinha trapaca|dente dentes|" +
            "fugir fugiu fugindo escapar|melhor preferido preferida favorito favorita|visitar visita|cozinha forno|porao adega|vizinho vizinha vizinhos|praia oceano|" +
            "ferias folga feriado|festa comemoracao|bebe recem|magia magico feitico magica encantado|rei majestade trono";
        static readonly Dictionary<string, int> Meanings = Alike.Split('|').SelectMany((group, i) => group.Split(' ').Select(word => (word, i))).GroupBy(p => p.word).ToDictionary(g => g.Key, g => g.First().i);

        /// <summary>"cheap" and "price", "stole" and "thief": one word can stand for the other. Both are plain.</summary>
        public static bool AlikeWords(string a, string b) => Meanings.TryGetValue(a, out int x) && Meanings.TryGetValue(b, out int y) && x == y;

        static string Singular(string word) => word.Length > 3 && word[word.Length - 1] == 's' && word[word.Length - 2] != 's' ? word.Substring(0, word.Length - 1) : word;

        /// <summary>One letter more, one less, or two that changed places. Not one letter for another: "batata" and "barata" are both right.</summary>
        static bool OneSlip(string a, string b)
        {
            if (a.Length > b.Length) (a, b) = (b, a);
            int i = 0;
            while (i < a.Length && a[i] == b[i]) i++;
            if (a.Length == b.Length) return i + 1 < a.Length && a[i] == b[i + 1] && a[i + 1] == b[i] && string.CompareOrdinal(a, i + 2, b, i + 2, a.Length) == 0;
            return b.Length == a.Length + 1 && string.CompareOrdinal(a, i, b, i + 1, b.Length) == 0;
        }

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
