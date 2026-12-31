# Pocket NPC

[English](../README.md)

IA de código aberto para personagens de jogo, **já treinada**. O jogador digita qualquer coisa, e o personagem entende o assunto e responde com uma fala que **você** escreveu.

**[Fale com a Mira e o Pip no navegador](https://aluisiodev.github.io/pocket-npc/)**, sem instalar nada.

![Um jogador escreve para a Mira, a dona da taverna do exemplo, e ela responde](talk.gif)

O exemplo que vem no pacote está em inglês. O personagem também entende português, e as falas são as que você escrever.

- **Já reconhece 100 assuntos.** O personagem responde aos que tiverem falas suas. Oi, piada, xingamento, "você está vivo?", comida, clima... em português do Brasil e em inglês, do jeito que as pessoas digitam: com gíria, erro e palavrão.
- **Você ensina os seus.** Crie um assunto, escreva umas 30 frases e aperte Train. Leva segundos, dentro da Unity.
- **Mostra o que não entendeu.** Enquanto você testa no editor, cada mensagem que ele não entendeu vai para uma lista, e um clique ensina.
- **Não é generativa.** Nunca inventa uma fala, então o personagem nunca diz algo que você não escreveu.
- **Funciona sem internet.** Um arquivo de 7 MB e C# puro. Sem servidor, sem chave, sem conta, sem placa de vídeo.
- **É aberta.** O código, o modelo e as 21 mil frases do treino estão aqui, tudo em MIT.

## Instalar

Feito para a Unity 2021.3 ou mais nova. Testado na Unity 2021.3 e na 6.7, no editor e em jogos exportados para Windows com Mono e IL2CPP.

**Pelo OpenUPM**, onde a Unity mostra as versões novas e atualiza com um clique. Com a [linha de comando do OpenUPM](https://openupm.com/docs/getting-started.html):

```
openupm add com.aluisiodev.pocket-npc
```

Ou à mão: em **Edit > Project Settings > Package Manager**, adicione um scoped registry chamado `OpenUPM`, com a URL `https://package.openupm.com` e o scope `com.aluisiodev`. Depois, em **Window > Package Manager**, abra **My Registries** e instale o Pocket NPC.

**Pelo GitHub:** em **Window > Package Manager**, aperte **+**, escolha **Add package from git URL** e cole:

```
https://github.com/aluisiodev/pocket-npc.git#v0.4.0
```

O `#v0.4.0` mantém o seu projeto nessa versão. Para atualizar, cole o endereço de novo com uma versão mais nova da página [Releases](https://github.com/aluisiodev/pocket-npc/releases).

Depois abra a aba **Samples** do pacote, importe o **Innkeeper**, abra a cena dele e aperte Play.

## Criar um personagem

1. **Assets > Create > Pocket NPC > Character** e depois **Open in Pocket NPC**, no Inspector.
2. Em **Language**, escreva `pt`. Assim a mensagem de ajuda, as condolências e a pergunta "É sobre...?" saem em português.
3. Escreva algumas falas para cada assunto da lista. **Add topic** tem os que já vêm prontos.
4. Para algo que só o seu jogo tem, escreva um nome ao lado de **New**. Escreva umas 30 maneiras de um jogador dizer aquilo, uma por linha, e aperte **Train**.
5. Converse com o personagem no lado direito da janela.

Com três falas ou mais por assunto, o personagem não parece uma máquina. Ele não repete nenhuma até o assunto acabar.

| Uma fala pode ter | Para que serve |
|---|---|
| When | Palavras como `onde, caverna`. A fala vem primeiro quando a mensagem tem uma delas. `por quê?`, `quanto?` e outras perguntas valem para todas as formas de perguntar, e `não` vale para qualquer frase que nega. `padeiro + onde?` pede as duas coisas |
| Mood | Qualquer palavra que o seu jogo entenda, como o nome de um rosto |
| If Yes, If No, If Why | O que o personagem diz se o jogador responder sim, não ou por quê |
| Follow Ups | O que o personagem diz quando o jogador pergunta sobre essa fala |
| `{word}` | Só em "Does not understand": uma palavra rara que o jogador usou |

## Continuar a conversa

As pessoas perguntam sobre o que acabaram de ouvir. Dê a cada fala as suas continuações, e o personagem consegue seguir a conversa:

> **Jogador:** quem é você?
> **Pip:** O seu dragão! Você não leu a etiqueta da calça?
> **Jogador:** que etiqueta?
> **Pip:** A pequenininha, do lado de dentro: "lavar com água fria, não passar, contém dragão".
> **Jogador:** kkk quem escreveu isso?
> **Pip:** A fábrica tava com pressa. Costuraram o bolso comigo dentro.

A primeira fala tem duas **Follow Ups**: uma para `etiqueta, o quê?` e outra para `quem?, escreveu`. Para todas as outras perguntas, adicione o assunto **About the last line** e escreva algumas respostas que combinem com qualquer fala, como "Por quê? Pergunta pra minha mãe, foi ela que começou."

Outros dois assuntos levam a conversa longe:

- **People and things they know.** O padeiro, o fantasma, a porta trancada: tudo que o jogador pode puxar a qualquer momento. Uma fala para `padeiro/pão + quem?` responde "quem é o padeiro?", e uma para `padeiro + onde?` responde "e onde ele mora?". O `+` pede as duas coisas, e a `/` pede uma delas.
- **Questions they ask.** Depois de responder, o personagem pergunta alguma coisa, uma de cada vez, e cada pergunta tem continuações para o que o jogador disser:

> **Mira:** Quatro moedas a noite, com café da manhã. Você ronca? É pra escolher o quarto.
> **Jogador:** minha esposa diz que sim
> **Mira:** Sempre tem testemunha. Então o quarto do fim do corredor, e a gente protege os inocentes.

Escreva uma para `sim`, uma para `não` e uma para `*`, que vale para qualquer outra resposta.

Quando a mensagem tem mais de uma frase, o personagem responde à última pergunta: "Quatro moedas? Tá caro. Faz por três?". Se a primeira frase responde ao que ele perguntou, ele comenta as duas.

O [tutorial](tutorial.md) (em inglês) faz um personagem inteiro desse jeito, do zero.

## Colocar no jogo

Sem código: ponha o **Character Chat** em um objeto, escolha o personagem, chame `Send` a partir do seu campo de texto e ligue o `On Reply` ao texto da tela. Ligue também o `On Needs Help`, para mostrar as mensagens de ajuda fora da voz do personagem. Se ficar vazio, elas vão para o `On Reply`.

Com código:

```csharp
using PocketNpc;

var talk = new Conversation(character);
Reply reply = talk.Answer("tem quarto livre?");
// reply.text, reply.mood, reply.topic, reply.chance, reply.understood, reply.needsHelp
```

A [referência](reference.md) (em inglês) tem tudo o que você pode chamar.

## Quanto acerta

Cada frase do pacote, lida por um modelo treinado sem ela:

| | Inglês | Português |
|---|---|---|
| Assunto certo | 63% | 63% |
| Não entendeu, mas deveria | 16% | 17% |
| Assunto errado | 22% | 20% |
| Mensagens sobre outra coisa, percebidas | 94% | 95% |
| Pedidos de ajuda percebidos | 88% | 78% |

Ou seja, cerca de uma em cada três mensagens não chega ao assunto certo. Ele só entende o "não" quando o jogador recusa alguma coisa ("não quero um quarto") ou quando você escreveu uma fala para isso: "não gosto de cerveja" ainda soa como "gosto de cerveja".

Para repetir esses números, use `dotnet run -c Release -- measure` dentro de `Tests~`. O arquivo [measurements.md](../Tests~/measurements.md) tem o resultado de cada assunto.

Nenhum jogador real está nesses testes. Todas as frases foram escritas para este projeto, pelo mesmo autor, então espere menos com os seus jogadores.

Isso vale para uma mensagem de cada vez. Em uma conversa, as continuações pesam mais. Conversamos com a Mira e o Pip da [demo](https://aluisiodev.github.io/pocket-npc/), reagindo ao que eles diziam, sempre em conversas que eles nunca tinham visto. Com a versão 0.3.0, 16 de 40 respostas fizeram sentido. Com esta, 69 de 80. A mesma pessoa escreveu as falas, conversou e julgou, e cada um dos dois tem mais de mil falas. Então vale como exemplo do que muitas falas conseguem, não como promessa. Um personagem novo começa com poucas e cresce com as mensagens que ele não entende.

## Quando um jogador não está bem

Se a mensagem parece de alguém que pode se machucar, o personagem para de atuar e `needsHelp` fica verdadeiro. O texto diz onde encontrar ajuda de verdade. Mostre com clareza e nunca remova. Em português, ele indica o 188 (CVV) e o 192.

Isto não é uma ferramenta médica e vai deixar passar algumas mensagens: no nosso teste, 12% em inglês e 22% em português. Se o jogador conta que alguém morreu, o personagem usa as condolências em vez de uma piada. Ele conhece as formas comuns de dizer isso, e muitas vezes não percebe as indiretas, como "fiquei viúva".

## Licença

[MIT](../LICENSE.md). Livre para qualquer uso, inclusive em jogos que você vende. Por favor, mantenha o aviso de autoria.

O Pocket NPC não é patrocinado pela Unity Technologies nem ligado a ela. Unity é uma marca da Unity Technologies.
