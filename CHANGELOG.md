# Changelog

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
