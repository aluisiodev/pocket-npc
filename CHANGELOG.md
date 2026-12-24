# Changelog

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
