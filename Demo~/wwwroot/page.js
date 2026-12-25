import { dotnet } from './_framework/dotnet.js';

const $ = id => document.getElementById(id);
const TEXT = {
  en: {
    title: 'The Last Lantern', intro: 'Talk to Mira, the innkeeper, or to Pip, the dragon on the counter. Type anything: Pocket NPC works out what you mean and picks a line written by hand. No generative AI, no server.',
    first: {Mira: "Come in, come in. Close the door, the cold is free but the fire isn't.", Pip: 'Psst. Down here. Next to the beer.'},
    hint: 'say something…', send: 'Say', loading: 'lighting the fire…', failed: 'The inn did not open. Reload the page.', with: 'Talk to', you: 'You',
    tries: {Mira: ['do you have a room?', 'tell me about the dragon', 'what is on the menu?', 'any gossip?'], Pip: ['are you a real dragon?', 'give me a coin', 'what do you eat?', 'tell me a joke']},
    panel: 'Guest book', label: 'What was understood', others: 'Best guesses of the model', nothing: 'Say something and watch this page.', sure: n => `${n}% sure`, rule: 'A rule decided, not the model.',
    lost: 'Not sure enough to answer', missing: who => `Understood, but nobody wrote lines about it for ${who}.`, how: 'In your game, the characters, topics and lines are yours. This is the same code that runs in Unity.',
    get: 'Get Pocket NPC free on GitHub', consent: 'Send what I type, to help Pocket NPC understand people better. No real names, please. Unticking deletes what I sent.',
    removed: 'Deleted.', kept: 'Could not delete. Tick and untick to try again.', private: 'With the box empty, nothing you type leaves this page.'
  },
  pt: {
    title: 'A Última Lanterna', intro: 'Fale com a Mira, dona da taverna, ou com o Pip, o dragão do balcão. Escreva o que quiser: o Pocket NPC descobre o assunto e escolhe uma fala escrita à mão. Sem IA generativa e sem servidor.',
    first: {Mira: 'Entra, entra. Fecha a porta, que o frio é de graça, mas o fogo não.', Pip: 'Psiu. Aqui embaixo. Do lado da cerveja.'},
    hint: 'fala alguma coisa…', send: 'Falar', loading: 'acendendo o fogo…', failed: 'A taverna não abriu. Recarregue a página.', with: 'Falar com', you: 'Você',
    tries: {Mira: ['tem quarto?', 'me fala do dragão', 'o que tem pra comer?', 'tem alguma fofoca?'], Pip: ['você é um dragão de verdade?', 'me dá uma moeda', 'o que você come?', 'conta uma piada']},
    panel: 'Livro de hóspedes', label: 'O que foi entendido', others: 'Melhores palpites do modelo', nothing: 'Fale algo e observe esta página.', sure: n => `${n}% de certeza`, rule: 'Quem decidiu foi uma regra, não o modelo.',
    lost: 'Sem certeza para responder', missing: who => `Entendeu, mas ninguém escreveu falas sobre isso para ${who === 'Pip' ? 'o Pip' : 'a Mira'}.`, how: 'No seu jogo, os personagens, os assuntos e as falas são seus. Este é o mesmo código que roda na Unity.',
    get: 'Baixar o Pocket NPC grátis no GitHub', consent: 'Enviar o que eu escrever, para ajudar o Pocket NPC a entender melhor as pessoas. Sem nomes reais, por favor. Desmarcar apaga o que enviei.',
    removed: 'Apagado.', kept: 'Não deu para apagar. Marque e desmarque para tentar de novo.', private: 'Com a caixa vazia, nada do que você escreve sai desta página.'
  }
};
const CHARACTERS = ['Mira', 'Pip'], names = {}, lines = {}, moods = {Mira: '', Pip: ''}, met = new Set();
let language = navigator.language.toLowerCase().startsWith('pt') ? 'pt' : 'en', who = 'Mira', demo = null, last = null;

// Only with the box ticked: the messages go to the server of the author's other project, lume-playtest, without the answers.
const SERVER = 'https://lume-playtest-l8ik.onrender.com/api/';
const session = [...crypto.getRandomValues(new Uint8Array(16))].map(b => b.toString(16).padStart(2, '0')).join('');
let sent = false, queue = Promise.resolve();
const post = (path, data) => queue = queue.then(() => fetch(SERVER + path, {method: 'POST', headers: {'Content-Type': 'application/json'}, body: JSON.stringify({session, ...data})})).then(r => r.ok, () => false);
const share = (text, r) => {
  if (!$('share').checked || r.needsHelp) return;
  sent = true;
  post('demo', {text, language, character: who, topic: r.missing || (r.understood ? r.topic : 'Unknown'), score: Math.min(1, r.chance)});
};
$('share').onchange = async () => {
  $('shared').textContent = '';
  if ($('share').checked || !sent) return;
  const gone = await post('delete', {});
  if (gone) sent = $('share').checked;
  $('shared').textContent = TEXT[language][gone ? 'removed' : 'kept'];
};

const say = (kind, speaker, text) => {
  const row = document.createElement('div');
  row.className = kind;
  row.append(Object.assign(document.createElement('b'), {textContent: speaker + ': '}), text);
  $('log').append(row); $('log').scrollTop = $('log').scrollHeight;
};
const draw = (name, mood) => { $(name.toLowerCase()).src = `${name.toLowerCase()}-${mood || 'normal'}.png`; };
const blink = name => {
  if (!moods[name]) { draw(name, 'blink'); setTimeout(() => draw(name, moods[name]), 150); }
};
setInterval(() => blink('Mira'), 4300);
setInterval(() => blink('Pip'), 3100);

const percent = chance => Math.round(chance * 100);
const called = topic => names[topic]?.[language] ?? topic;
const showReading = () => {
  const t = TEXT[language], r = last;
  $('read').className = r && !r.understood ? 'unsure' : '';
  $('label').hidden = $('others').hidden = !r;
  $('topic').textContent = !r ? t.nothing : r.missing ? called(r.missing) : r.understood ? called(r.topic) : t.lost;
  $('sure').textContent = !r ? '' : r.missing ? t.missing(who) : !r.understood ? '' : r.chance >= 1 ? t.rule : t.sure(percent(r.chance));
  $('guesses').replaceChildren(...(r?.guesses ?? []).map(g => {
    const row = document.createElement('li'), words = document.createElement('span'), bar = document.createElement('div'), full = document.createElement('i');
    words.append(called(g.topic), Object.assign(document.createElement('span'), {textContent: percent(g.chance) + '%'}));
    bar.className = 'bar'; full.style.width = percent(g.chance) + '%'; bar.append(full);
    row.append(words, bar);
    return row;
  }));
};
const talk = (text, typed) => {
  text = text.trim();
  if (!text || !demo) return;
  const t = TEXT[language];
  say('me', t.you, text);
  last = JSON.parse(demo.Answer(who, text));
  if (typed) share(text, last);
  say(last.needsHelp ? 'help' : who, last.needsHelp ? 'Pocket NPC' : who, last.text);
  draw(who, moods[who] = last.needsHelp ? '' : last.mood);
  showReading();
};
const turnTo = name => {
  who = name;
  const t = TEXT[language];
  for (const c of CHARACTERS) $('to-' + c.toLowerCase()).ariaPressed = String(c === name);
  if (!met.has(name)) { met.add(name); say(name, name, t.first[name]); }
  $('try').replaceChildren(...t.tries[name].map(text => {
    const b = Object.assign(document.createElement('button'), {type: 'button', textContent: text, disabled: !demo});
    b.onclick = () => talk(text);
    return b;
  }));
};
const setLanguage = l => {
  language = l;
  const t = TEXT[l];
  document.documentElement.lang = l === 'pt' ? 'pt-BR' : 'en';
  document.title = 'Pocket NPC: ' + t.title;
  for (const id of ['title', 'intro', 'send', 'panel', 'label', 'others', 'how', 'get', 'private', 'consent', 'with']) $(id).textContent = t[id];
  $('text').placeholder = $('text').ariaLabel = t.hint;
  $('state').textContent = demo ? '' : t.loading;
  $('en').ariaPressed = String(l === 'en'); $('pt').ariaPressed = String(l === 'pt');
  $('log').replaceChildren(); met.clear(); last = null;
  for (const c of CHARACTERS) { draw(c, moods[c] = ''); demo?.Start(c, l, lines[c]); }
  turnTo(who);
  showReading();
};
$('en').onclick = () => setLanguage('en');
$('pt').onclick = () => setLanguage('pt');
$('to-mira').onclick = $('pick-mira').onclick = () => turnTo('Mira');
$('to-pip').onclick = $('pick-pip').onclick = () => turnTo('Pip');
$('form').onsubmit = e => { e.preventDefault(); talk($('text').value, true); $('text').value = ''; };
setLanguage(language);

try {
  const read = async url => { const r = await fetch(url); if (!r.ok) throw new Error(url); return r; };
  const text = async url => (await (await read(url)).text()).replaceAll('\r', '');
  const [runtime, model, topics] = await Promise.all([dotnet.create(), read('model.bytes').then(r => r.arrayBuffer()), text('topics.tsv'),
    ...CHARACTERS.map(async c => { lines[c] = await text(c.toLowerCase() + '.tsv'); })]);
  for (const [topic, en, pt] of topics.trim().split('\n').map(l => l.split('\t'))) names[topic] = {en, pt};
  const exported = (await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)).Demo;
  exported.Load(new Uint8Array(model));
  demo = exported;
  $('text').disabled = $('send').disabled = false;
  setLanguage(language);
} catch (error) {
  console.error(error);
  $('state').textContent = TEXT[language].failed;
}
