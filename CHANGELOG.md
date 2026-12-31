# Changelog

## 0.4.0

- Characters go on talking about what they have just said. A line can have **Follow Ups**: "Didn't you read the label?" "What label?" "The small one inside." Each one is called by a word or by a kind of question, such as `who?`, in English and Portuguese.
- **About the last line**, a topic for the questions that no follow-up covers: "why?", "really?", "what do you mean?" and remarks such as "that's a lot".
- A message with more than one sentence gets an answer to its last question. "Hi, do you have a room?" is not only a greeting anymore.
- **People and things they know**, a topic for whatever the player may bring up at any time: "who's the baker?", "and where does he live?".
- **Questions they ask**, a topic for what the character asks back, one question at a time, with follow-ups for each kind of answer.
- **When** understands more: `baker + where?` needs both, `baker/bread` one of them, `*` is any remark, `?` any question, `back?` is "and you?" and `don't worry...` any remark of that kind.
- When a message answers the character and also asks or says something else, the character replies to both.
- "Sure", "of course" and "nope" count as yes and no at the start of a longer answer. "A sandwich, but don't touch the ham" is no "no", and neither is the Portuguese "no", which means "in the".
- "I don't want a room" is read as turning down the room. A line can be written for `not`.
- When a character has nothing to say about its best guess, it tries the second one.
- "I want to" and "quero", alone, no longer show the help message, unless they answer a line about dying or getting hurt.
- Mira, in the sample, has 82 follow-ups, 146 lines about the last line, 23 about what she knows and 6 questions. In the demo, she and Pip have more than a thousand lines each, and 13 topics more, such as their age, each other, the price and the locked door.
- In new talks with the two of the demo, 69 of 80 answers made sense. With 0.3.0, 16 of 40.
- The demo answers truthfully about what is saved: only what you chose to send.
- Characters made before keep working. Without the new topics, 15 of 1,235 test messages get another topic than in 0.3.0.
- On OpenUPM: the README shows how to install and update from there.
- A demo in the browser: an inn with Mira and Pip, a pocket dragon, and a guest book that shows what the package understood. Visitors who tick a box send what they type, to help the package understand people better.
- 77 test messages were also in the phrases, or differed only by an accent, a comma or a hyphen: they left `Tests~/data`, and the test now checks for it. The numbers stay about the same.
- The README says that indirect ways of talking about a death are often missed.
- About 0.3.0: the README used to cite 1,780 real messages. They belong to other people and cannot be published, so nobody could repeat that number, and it left.

## 0.3.0

- More ways of saying that someone died: "my grandma passed on Sunday", "we had a miscarriage", "minha irmã partiu ontem", "não resistiu", "virou estrelinha". Each one comes with messages that only look like it, such as "my brother passed his exam on Sunday" and "partiu praia".
- The numbers of the README can be repeated: `dotnet run -c Release -- measure`. The messages are in `Tests~/data`, the result for each topic in `Tests~/measurements.md` and every confusion in `Tests~/confusions.tsv`.
- A character called Will no longer reads "will you help me?" as its name.
- A long message about something else no longer gets a line about the last topic.
- **Sure Enough** and **Stays On Topic** in the character: how sure the model must be, and how much a message leans towards the last topic.
- Changing the language, or a name used inside your phrases, asks you to train again. Characters that are not in English and have phrases of their own will ask for it once.
- "How do I end my life insurance" does not show the help message.
- A tutorial, a list of everything you can call, the README in Portuguese and a guide to contribute.

## 0.2.2

- Fixes a mistake of 0.2.1: "my brother killed himself, we used to watch every movie together" gets condolences and the help message again. Words such as "movie" or "game" now only matter when the message says just "he" or "she".
- "I lost my dog when we moved, he didn't survive the trip" is read as a loss.
- The first version with a tag, so a project can stay on it.

## 0.2.1

- Fixes a mistake of 0.2.0: "I lost my mom last spring, we used to walk in the park" gets condolences again. Only the words right after the person now decide, and searching for someone only counts for pets.
- "The villain killed himself at the end of the movie" and "he shot himself in the foot" no longer show the help message.
- Losing someone to suicide gets condolences and the help message, together.
- `Tests~/rules-unseen.tsv`: messages written after the rules, to show how they do on something new.

## 0.2.0

- The help message always reaches the screen: when nothing is connected to On Needs Help, it goes to On Reply.
- Characters in Portuguese have the help, condolences and "is it about" texts in Portuguese, with the helpline of Brazil (188). Texts you changed stay as they are.
- "I lost my cat, have you seen her?" and "my dad is dead set on it" are no longer read as a death. More ways of asking for help are noticed, and so is losing someone to suicide.
- The model carries the names of its topics, so an update can change them without breaking the characters you already made. `Character.minScore` is now `WordReader.minScore`.
- New tests for all of this.

## 0.1.1

- The Innkeeper sample now compiles in an empty project: the package asks for Unity UI, which comes with the editor.
- "Yesss", "nooo" and "no need" count as yes and no.
- 139 new phrases in English and Portuguese, and the model trained again with them.

## 0.1.0

First version: the trained model, the conversation, the Pocket NPC window and the Innkeeper sample.
