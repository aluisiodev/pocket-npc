import { dotnet } from './_framework/dotnet.js';

const $ = id => document.getElementById(id);
const TEXT = {
  en: {
    title: 'Pocket NPC: talk to Pip', intro: 'Pip is a dragon who lives in your pocket. Type anything: he works out what you mean and picks a line that was written by hand. No generative AI, no server.',
    first: 'Hey, light! Somebody opened the pocket. Who is it?', hint: 'say something…', send: 'Send', loading: 'climbing up the pocket…', awake: 'awake', failed: 'He did not load. Reload the page.',
    tries: ['are you a real dragon?', 'tell me a joke', 'im so tired today', 'what do you eat?', 'is this chatgpt?'],
    panel: 'What he understood', label: 'Topic', others: 'Best guesses of the model', nothing: 'Say something and watch.', sure: n => `${n}% sure`, rule: 'A rule decided, not the model.',
    lost: 'Not sure enough to answer', missing: 'Understood, but nobody wrote lines about it for Pip.', how: 'In your game, the topics and the lines are yours. This is the same code that runs in Unity.',
    get: 'Get it free on GitHub', private: 'Nothing you type leaves this page.'
  },
  pt: {
    title: 'Pocket NPC: fale com o Pip', intro: 'O Pip é um dragão que mora no seu bolso. Escreva o que quiser: ele descobre o assunto e escolhe uma fala que foi escrita à mão. Sem IA generativa e sem servidor.',
    first: 'Opa, luz! Alguém abriu o bolso. Quem é?', hint: 'fala comigo…', send: 'Enviar', loading: 'subindo pelo bolso…', awake: 'acordado', failed: 'Ele não carregou. Recarregue a página.',
    tries: ['você é um dragão de verdade?', 'conta uma piada', 'to mt cansado hj', 'o que você come?', 'isso é o chatgpt?'],
    panel: 'O que ele entendeu', label: 'Assunto', others: 'Melhores palpites do modelo', nothing: 'Escreva algo e observe.', sure: n => `${n}% de certeza`, rule: 'Quem decidiu foi uma regra, não o modelo.',
    lost: 'Sem certeza para responder', missing: 'Entendeu, mas ninguém escreveu falas sobre isso para o Pip.', how: 'No seu jogo, os assuntos e as falas são seus. Este é o mesmo código que roda na Unity.',
    get: 'Baixar grátis no GitHub', private: 'Nada do que você escreve sai desta página.'
  }
};
let language = navigator.language.toLowerCase().startsWith('pt') ? 'pt' : 'en', pip = null, names = {}, last = null, blink;

const say = (who, text) => {
  const row = document.createElement('div');
  row.className = who; row.textContent = text;
  $('log').append(row); $('log').scrollTop = $('log').scrollHeight;
};
const face = mood => {
  clearInterval(blink);
  $('face').src = `${mood || 'normal'}.png`;
  if (!mood) blink = setInterval(() => { $('face').src = 'blink.png'; setTimeout(() => { if ($('face').src.endsWith('blink.png')) $('face').src = 'normal.png'; }, 160); }, 4200);
};
const percent = chance => Math.round(chance * 100);
const name = topic => names[topic]?.[language] ?? topic;
const bar = chance => {
  const box = document.createElement('div'), full = document.createElement('i');
  box.className = 'bar'; full.style.width = percent(chance) + '%'; box.append(full);
  return box;
};
const showReading = () => {
  const t = TEXT[language], r = last;
  $('read').className = r && !r.understood ? 'unsure' : '';
  $('topic').textContent = !r ? t.nothing : r.missing ? name(r.missing) : r.understood ? name(r.topic) : t.lost;
  $('label').hidden = !r;
  $('sure').textContent = !r ? '' : r.missing ? t.missing : !r.understood ? '' : r.chance >= 1 ? t.rule : t.sure(percent(r.chance));
  $('others').hidden = !r;
  $('guesses').replaceChildren(...(r?.guesses ?? []).map(g => {
    const row = document.createElement('li'), words = document.createElement('span');
    words.append(name(g.topic), Object.assign(document.createElement('b'), {textContent: percent(g.chance) + '%'}));
    row.append(words, bar(g.chance));
    return row;
  }));
};
const talk = text => {
  text = text.trim();
  if (!text || !pip) return;
  say('me', text);
  last = JSON.parse(pip.Answer(text));
  say(last.needsHelp ? 'help' : 'pip', last.text);
  face(last.needsHelp ? '' : last.mood);
  showReading();
};
const setLanguage = l => {
  language = l;
  const t = TEXT[l];
  document.documentElement.lang = l === 'pt' ? 'pt-BR' : 'en';
  document.title = $('title').textContent = t.title;
  for (const id of ['intro', 'send', 'panel', 'label', 'others', 'how', 'get', 'private']) $(id).textContent = t[id];
  $('text').placeholder = $('text').ariaLabel = t.hint;
  $('state').textContent = pip ? t.awake : t.loading;
  $('en').ariaPressed = String(l === 'en'); $('pt').ariaPressed = String(l === 'pt');
  $('try').replaceChildren(...t.tries.map(text => {
    const b = Object.assign(document.createElement('button'), {type: 'button', textContent: text, disabled: !pip});
    b.onclick = () => talk(text);
    return b;
  }));
  $('log').replaceChildren(); last = null; face('');
  say('pip', t.first);
  pip?.Start(l);
  showReading();
};
$('en').onclick = () => setLanguage('en');
$('pt').onclick = () => setLanguage('pt');
$('form').onsubmit = e => { e.preventDefault(); talk($('text').value); $('text').value = ''; };
setLanguage(language);

try {
  const read = async url => { const r = await fetch(url); if (!r.ok) throw new Error(url); return r; };
  const [runtime, model, lines, topics] = await Promise.all([
    dotnet.create(), read('model.bytes').then(r => r.arrayBuffer()), read('pip.tsv').then(r => r.text()), read('topics.tsv').then(r => r.text())]);
  for (const [topic, en, pt] of topics.trim().split(/\r?\n/).map(l => l.split('\t'))) names[topic] = {en, pt};
  const demo = (await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)).Demo;
  demo.Load(new Uint8Array(model), lines.replaceAll('\r', ''));
  pip = demo;
  $('text').disabled = $('send').disabled = false;
  setLanguage(language);
} catch (error) {
  console.error(error);
  $('state').textContent = TEXT[language].failed;
}
