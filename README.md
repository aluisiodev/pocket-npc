# Pocket NPC

Open-source AI for game characters, **already trained**. Your player types anything, and the character understands what it is about and answers with a line **you** wrote.

```
> got any rooms left?
Mira: One room left, over the kitchen. Four coins, and it smells of bread. Do you want it?
> yes
Mira: It's yours. Second door. Don't open the first one.
> i heard theres a dragon up there
Mira: Keep your voice down. Half this room lost a barn to it. Are you going up there?
> how do i kill it
Mira: Forty knights stopped here on the way up. I still have their coats.
```

- **It already recognizes 100 topics.** Your character answers the ones you write lines for. Hello, jokes, insults, "are you alive?", food, the weather... in English and Brazilian Portuguese, the way people really type: slang, typos and swear words included.
- **You teach it yours.** Add a topic, write about 30 phrases and press Train. It takes seconds, inside Unity.
- **It shows what it missed.** While you test in the editor, every message it did not understand goes to a list, and one click teaches it.
- **Not generative.** It never makes up a line, so the character never says something you did not write.
- **Offline.** One 7 MB file and plain C#. No server, no key, no account, no graphics card, nothing else to install.
- **Open.** The code, the model and the 21,000 phrases it learned from are here, all MIT.

## Install

Made for Unity 2021.3 or newer. Tested in Unity 2021.3 and 6.7, in the editor and in Windows builds with Mono and IL2CPP. If it fails in your version, please open an issue.

In **Window > Package Manager**, press **+**, choose **Add package from git URL** and paste:

```
https://github.com/aluisiodev/pocket-npc.git#v0.2.2
```

`#v0.2.2` keeps your project on that version. To update, paste the address again with a newer one from [Releases](https://github.com/aluisiodev/pocket-npc/releases). Without it, you get whatever is newest.

Then open the **Samples** tab of the package, import **Innkeeper**, open its scene and press Play.

## Make a character

1. **Assets > Create > Pocket NPC > Character**, then press **Open in Pocket NPC** in the Inspector.
2. Write a few lines for each topic in the list. **Add topic** has the built-in ones.
3. For something only your game has, type a name next to **New**. Write about 30 ways a player would say it, one per line, and press **Train**.
4. Talk to the character on the right side of the window.

Three lines or more per topic keep a character from sounding like a machine. It does not repeat one until the topic runs out.

| A line can have | What it does |
|---|---|
| When | Words such as `where, cave`. The line comes first when the message has one of them |
| Mood | Any word your game understands, such as the name of a face |
| If Yes, If No, If Why | What the character says if the player answers this line that way |
| `{word}` | Only in "Does not understand": a rare word the player used |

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

Every message is broken into words, pairs of words and pieces of words. Each one falls into one of 65,536 buckets, and rare ones count more. Every topic has one weight per bucket, learned with logistic regression. A few rules handle what comes right after a line, such as "yes", "why" and "where is it?".

It reads words, not meaning. A sentence with no familiar words is not understood, and that is what the list of missed messages is for.

## How good is it

The right topic, measured on messages that were not used for training:

| Test | English | Portuguese |
|---|---|---|
| Conversations with 40 invented players, 102 topics | 63% | 64% |
| Slang, swear words and words with two meanings | 70% | 87% |
| 1,780 real messages about other subjects, noticed as not understood | 77% | 89% |

In other words, about one in three messages does not reach the right topic. It also does not read "not": "I don't want a room" sounds like "I want a room".

The first two tests were written by the same author as the phrases, so expect a little less with real players. The more you play and teach, the better your character gets.

## When a player is not well

If a message sounds like the player may hurt themselves, the character stops acting and `needsHelp` is true. The text tells where to find real help. Show it plainly, and never remove it. This is not a medical tool and it will miss some messages. The original text is in English, or in Portuguese for characters whose language is `pt`. Check it for every country where your game is sold, and write your own for other languages. If a player says someone died, the character uses its condolences instead of a joke.

## Good to know

- The phrases include insults and swear words, because players use them. Slurs were left out.
- The phrases talk to a character called Lume, from the game this started in. Your character's name is read in her place.
- For another language, write phrases in it for every topic you want. The built-in phrases are only in English and Portuguese.
- The reader and the trainer are plain C# and also run outside Unity. Take `Runtime/WordReader.cs`, `Runtime/OlderUnity.cs` and `Editor/Trainer.cs`.
- Every change is tested on Linux, Mac and Windows, without Unity. To run the same test, use `dotnet run -c Release` inside `Tests~`.

## License

[MIT](LICENSE.md). Free for anything, games you sell included. Please keep the copyright notice.

Pocket NPC is not sponsored by or affiliated with Unity Technologies. Unity is a trademark of Unity Technologies.
