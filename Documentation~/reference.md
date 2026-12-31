# Reference

Everything is in the namespace `PocketNpc`.

## Conversation

One player talking to one character. It remembers the last line, so "yes", "no", "why" and "what label?" make sense.

| | |
|---|---|
| `new Conversation(character)` | Starts a talk. Makes a reader of its own |
| `new Conversation(character, reader)` | The same, with a reader you already have |
| `Reply Answer(string message)` | The answer to what the player typed. Never null |

It lives in memory only. To start again, make a new one.

## Reply

| Field | |
|---|---|
| `text` | What to show. When the message has two parts, or when the character asks something back, it is more than one line |
| `mood` | The mood you gave the line, or empty |
| `topic` | What the message was about, or `Character.Unknown`. `Character.LastLine` when the answer is one of the lines that fit after anything, and `Character.Knows` when it is about something the character knows |
| `chance` | From 0 to 1. It is 1 when a rule decided. Use it to compare messages, not as a real probability |
| `needsHelp` | The player may be in danger, or lost someone to suicide. Show `text` plainly |
| `understood` | False when the character did not understand, even if it found something to say about its last line |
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

## Line and FollowUp

| Field of `Line` | |
|---|---|
| `text`, `mood` | What the character says, and how |
| `when` | What calls the line. See below |
| `ifYes`, `ifNo`, `ifWhy` | The answer to a plain yes, no or why |
| `followUps` | A list of `FollowUp`, each with `when`, `text` and `mood`. Each one is said once, while the talk is still about this line |

`when` takes entries separated by commas:

| Entry | Matches |
|---|---|
| `label` | The word, also in the plural |
| `why?` `who?` `where?` `when?` `how?` `what?` | That kind of question, in English or Portuguese: `why?` also matches "how come" and "por que" |
| `how much?` | Any amount: how many, how long, how old |
| `what name?` | "What's his name?", "how is she called?" |
| `really?` | "Are you sure?", "seriously?" |
| `what do you mean?` | "I don't get it" |
| `is it?` | Any yes or no question |
| `?` | Any question |
| `back?` | "And you?" |
| `yes` `no` | An answer that starts that way: "sure", "of course", "nope", "never" |
| `not` | A sentence that says no |
| `don't worry...` | A remark of that kind. Write any example and end it with `...`: `I want a sword...`, `it's a deal...`, `you are funny...`, `my horse is tired...`, `bring me a bowl...` |
| `*` | Any remark. Only in follow-ups |

And they can be put together:

| Entry | Matches |
|---|---|
| `baker/bread` | One of the words |
| `baker/bread + where?` | One of the words, and the question |

The line that suits the message best wins: a rare word counts more than a common one, and two parts more than one.

## Topics that nobody has to teach

They have no phrases. Their lines wait for words, whatever the talk is about.

| Topic | In the window | |
|---|---|---|
| `Character.Unknown` | Does not understand | `{word}` becomes a rare word of the message |
| `Character.LastLine` | About the last line | Questions and remarks about any other line. The ones with an empty `when` answer remarks, such as "that's a lot" |
| `Character.Knows` | People and things they know | Whatever can come up at any time. Each line is said once |
| `Character.Asks` | Questions they ask | Asked after an answer that asks nothing, one at a time and each one once. `when` has the words that bring it up, or is empty. It is not asked when the player has just asked something back, in serious moments, or after a line whose mood is `sad` |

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

- It reads "not" only when the player turns something down, or when a line is written for `not`. "I don't like beer" sounds like "I like beer".
- It does not save the talk, and does not know the state of your game. Use `topic` to connect the two.
- It only knows English and Brazilian Portuguese, until you write phrases in another language.
