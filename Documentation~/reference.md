# Reference

Everything is in the namespace `PocketNpc`.

## Conversation

One player talking to one character. It remembers the last line, so "yes", "no" and "why" make sense.

| | |
|---|---|
| `new Conversation(character)` | Starts a talk. Makes a reader of its own |
| `new Conversation(character, reader)` | The same, with a reader you already have |
| `Reply Answer(string message)` | The answer to what the player typed. Never null |

It lives in memory only. To start again, make a new one.

## Reply

| Field | |
|---|---|
| `text` | What to show |
| `mood` | The mood you gave the line, or empty |
| `topic` | What the message was about, or `Character.Unknown` |
| `chance` | From 0 to 1. It is 1 when a rule decided. Use it to compare messages, not as a real probability |
| `needsHelp` | The player may be in danger, or lost someone to suicide. Show `text` plainly |
| `understood` | False when the character did not understand |
| `missingTopic` | The topic of the message, when the character has no lines about it |

## CharacterChat

The component that connects a character to your screen.

| | |
|---|---|
| `Send(string message)` | Sends what the player typed |
| `Character` | The character. Changing it starts a new talk |
| `LastReply` | The whole `Reply` of the last message |
| `onReply` | The text of every answer |
| `onMood` | The mood of the line, when it has one |
| `onNeedsHelp` | The help message. When nothing is connected, it goes to `onReply` |
| `onNotUnderstood` | What the player typed when the character did not understand |

Call `AddListener` on the field itself, as in `chat.onNeedsHelp.AddListener(...)`. Through a variable of type `UnityEvent<string>`, the component cannot tell that somebody is listening, and the help message goes to `onReply` too.

## Character

| Field | |
|---|---|
| `characterName` | The name players use. A name that is also a word, such as Will, only counts next to a comma or at the end: "hi Will" |
| `language` | `en`, `pt` or any other code |
| `topics` | The topics, each with `intent`, `about`, `phrases` and `lines` |
| `askWhich`, `condolences`, `help` | The three texts for special moments |
| `sureEnough` | How sure the model must be to answer. 0 uses the value of the model, 0.13 |
| `staysOnTopic` | How much a message leans towards the last topic. 1 turns it off |
| `model` | The trained model. The Train button fills it in |
| `CreateReader()` | A reader that several characters can share |

## WordReader

Only the reading, without lines. It works outside Unity too.

| | |
|---|---|
| `new WordReader(bytes)` | Opens a model |
| `double[] Chances(string message)` | One number per topic, in the order of `intents` |
| `intents` | The names of the topics |
| `minScore` | Below this, the message was not understood |
| `static string Clean(string text)` | The message as the model sees it |

Reading one message takes well under a millisecond on a computer. The model takes about 7 MB of memory.

## What it does not do

- It does not read "not": "I don't want a room" sounds like "I want a room".
- It does not save the talk, and does not know the state of your game. Use `topic` to connect the two.
- It only knows English and Brazilian Portuguese, until you write phrases in another language.
