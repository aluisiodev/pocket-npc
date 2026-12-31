# Pocket NPC

[Português](Documentation~/README.pt-BR.md) · [Tutorial](Documentation~/tutorial.md) · [Reference](Documentation~/reference.md) · [Contributing](.github/CONTRIBUTING.md)

Open-source AI for game characters, **already trained**. Your player types anything, and the character understands what it is about and answers with a line **you** wrote.

**[Talk to Mira and Pip in your browser](https://aluisiodev.github.io/pocket-npc/)**, without installing anything.

![A player types to Mira, the innkeeper of the sample, and she answers](Documentation~/talk.gif)

- **It already recognizes 100 topics.** Your character answers the ones you write lines for. Hello, jokes, insults, "are you alive?", food, the weather... in English and Brazilian Portuguese, the way people really type: slang, typos and swear words included.
- **You teach it yours.** Add a topic, write about 30 phrases and press Train. It takes seconds, inside Unity.
- **It shows what it missed.** While you test in the editor, every message it did not understand goes to a list, and one click teaches it.
- **Not generative.** It never makes up a line, so the character never says something you did not write.
- **Offline.** One 7 MB file and plain C#. No server, no key, no account, no graphics card, nothing else to install.
- **Open.** The code, the model and the 21,000 phrases it learned from are here, all MIT.

## Install

Made for Unity 2021.3 or newer. Tested in Unity 2021.3 and 6.7, in the editor and in Windows builds with Mono and IL2CPP. If it fails in your version, please open an issue.

**From OpenUPM**, where Unity shows new versions and updates them with a click. With the [OpenUPM command line](https://openupm.com/docs/getting-started.html):

```
openupm add com.aluisiodev.pocket-npc
```

Or by hand: in **Edit > Project Settings > Package Manager**, add a scoped registry named `OpenUPM`, with the URL `https://package.openupm.com` and the scope `com.aluisiodev`. Then, in **Window > Package Manager**, open **My Registries** and install Pocket NPC.

**From GitHub:** in **Window > Package Manager**, press **+**, choose **Add package from git URL** and paste:

```
https://github.com/aluisiodev/pocket-npc.git#v0.4.0
```

`#v0.4.0` keeps your project on that version. To update, paste the address again with a newer one from [Releases](https://github.com/aluisiodev/pocket-npc/releases). Without it, you get whatever is newest.

Then open the **Samples** tab of the package, import **Innkeeper**, open its scene and press Play.

## Make a character

1. **Assets > Create > Pocket NPC > Character**, then press **Open in Pocket NPC** in the Inspector.
2. Write a few lines for each topic in the list. **Add topic** has the built-in ones.
3. For something only your game has, type a name next to **New**. Write about 30 ways a player would say it, one per line, and press **Train**.
4. Talk to the character on the right side of the window.

The [tutorial](Documentation~/tutorial.md) makes a whole character this way, from nothing.

Three lines or more per topic keep a character from sounding like a machine. It does not repeat one until the topic runs out.

| A line can have | What it does |
|---|---|
| When | Words such as `where, cave`. The line comes first when the message has one of them. `why?`, `how much?` and other questions stand for every way of asking, and `not` for any sentence that says no. `baker + where?` needs both |
| Mood | Any word your game understands, such as the name of a face |
| If Yes, If No, If Why | What the character says if the player answers this line that way |
| Follow Ups | What the character says when the player asks about this line |
| `{word}` | Only in "Does not understand": a rare word the player used |

## Keep the talk going

People ask about what they have just heard. Give a line its own follow-ups, and the character can go on:

> **Player:** who are you?
> **Pip:** Your dragon! Didn't you read the label on the pants?
> **Player:** what label?
> **Pip:** The small one inside: "wash cold, do not iron, contains dragon".
> **Player:** lol who wrote that?
> **Pip:** The factory was in a hurry. They sewed the pocket with me inside.

The first line has two **Follow Ups**: one for `label, what?` and one for `who?, wrote`. For every other question, add the topic **About the last line** and write a few answers that fit after anything, such as "Why? Ask my mother, she started it."

Two more topics carry a talk a long way:

- **People and things they know.** The baker, the ghost, the locked door: whatever the player may bring up at any time. A line for `baker/bread + who?` answers "who's the baker?", and one for `baker + where?` answers "and where does he live?". The `+` asks for both, and the `/` for one of them.
- **Questions they ask.** After an answer, the character asks something back, one question at a time, and each one has follow-ups for what players say:

> **Mira:** Four coins a night, breakfast included. Do you snore? It's for choosing the room.
> **Player:** my wife says I do
> **Mira:** There's always a witness. Room at the end of the hall, then, and we protect the innocent.

Write one for `yes`, one for `no/not` and one for `*`, which stands for any other answer.

When a message has more than one sentence, the character answers the last question: "Four coins? That's a lot. Can you do three?". If the first one answers its own question, it replies to both.

## Put it in your game

Without code: add **Character Chat** to an object, choose the character, call `Send` from your input field and connect `On Reply` to your text. Connect `On Needs Help` too, to show help messages plainly, outside the character's voice. If you leave it empty, they go to `On Reply`.

With code:

```csharp
using PocketNpc;

var talk = new Conversation(character);
Reply reply = talk.Answer("do you have a room?");
// reply.text, reply.mood, reply.topic, reply.chance, reply.understood, reply.needsHelp
```

Several characters can share one model: `new Conversation(character, reader)`, with `var reader = character.CreateReader()`.

If you only want to know what a message is about, use `reader.Chances("are you alive?")`. It gives one number per topic, in the order of `reader.intents`.

## How it works

Every message is broken into words, pairs of words and pieces of words. Each one falls into one of 65,536 buckets, and rare ones count more. Every topic has one weight per bucket, learned with logistic regression. A few rules handle what comes right after a line, such as "yes", "what label?" and "where is it?".

It reads words, not meaning. A sentence with no familiar words is not understood, and that is what the list of missed messages is for.

## How good is it

Each phrase of the package, read by a model that was trained without it:

| | English | Portuguese |
|---|---|---|
| Right topic | 63% | 63% |
| Not understood, but should be | 16% | 17% |
| Wrong topic | 22% | 20% |
| Messages about something else, noticed | 94% | 95% |
| Messages asking for help, noticed | 88% | 78% |

In other words, about one in three messages does not reach the right topic. It reads "not" only when the player turns something down ("I don't want a room") or when you wrote a line for it: "I don't like beer" still sounds like "I like beer".

To get these numbers yourself, use `dotnet run -c Release -- measure` inside `Tests~`. It takes less than a minute. [measurements.md](Tests~/measurements.md) has every topic, and a second test with invented players.

No real player is in these tests. All the phrases and messages were written for this project, by the same author, so expect less with your players. The more you play and teach, the better your character gets.

That is one message at a time. In a talk, follow-ups matter more. We talked to Mira and Pip of the [demo](https://aluisiodev.github.io/pocket-npc/), answering what they said, always in talks they had never seen. With version 0.3.0, 16 of 40 answers made sense. With this one, 69 of 80. The same person wrote the lines, talked and judged, and each of the two has more than a thousand lines. So take it as what many lines can do, not as a promise. A new character starts with a few and grows with the messages it misses.

## When a player is not well

If a message sounds like the player may hurt themselves, the character stops acting and `needsHelp` is true. The text tells where to find real help. Show it plainly, and never remove it. This is not a medical tool and it will miss some messages: in our own test, 12% in English and 22% in Portuguese. The original text is in English, or in Portuguese for characters whose language is `pt`. Check it for every country where your game is sold, and write your own for other languages. If a player says someone died, the character uses its condolences instead of a joke. It knows the common ways of saying it, and often misses indirect ones, such as "I'm a widow now".

## Good to know

- The phrases include insults and swear words, because players use them. Slurs were left out.
- The phrases talk to a character called Lume, from the game this started in. Your character's name is read in her place.
- Each model takes about 7 MB of memory. Characters that share a reader share it.
- For another language, write phrases in it for every topic you want. The built-in phrases are only in English and Portuguese.
- The reader and the trainer are plain C# and also run outside Unity. Take `Runtime/WordReader.cs`, `Runtime/OlderUnity.cs` and `Editor/Trainer.cs`.
- Every change is tested on Linux, Mac and Windows, without Unity. To run the same test, use `dotnet run -c Release` inside `Tests~`.

## License

[MIT](LICENSE.md). Free for anything, games you sell included. Please keep the copyright notice.

Pocket NPC is not sponsored by or affiliated with Unity Technologies. Unity is a trademark of Unity Technologies.
