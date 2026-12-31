# Your first character

A lighthouse keeper who talks about the light, the sea and a missing boat. No code until the last step.

## 1. Install

In **Window > Package Manager**, press **+**, choose **Add package from git URL** and paste the address from the [README](../README.md#install).

## 2. Create the character

1. In the Project window, right-click and choose **Create > Pocket NPC > Character**. Name the file `Keeper`.
2. In the Inspector, press **Open in Pocket NPC**. The window has the topics on the left and a chat on the right.
3. In **Character Name**, write `Tomas`. Players will call him by this name.
4. In **Language**, keep `en`. Use `pt` if his lines are in Portuguese: the help message changes with it.

## 3. Write lines for topics it already knows

A new character starts with the topics that come up in almost every talk. They already understand players, and only need your lines. Open **Greeting** and add three:

```
Mind the step. Everyone finds it with their knee.
Evening. If you came for the view, it's fog until Thursday.
You climbed all of it? Sit down before you fall down.
```

Do the same for **Identity** ("who are you?") and for **Does not understand**. That last one is what players will see most at first, so make it sound like him:

```
The wind took that. Say it again?
"{word}"? Not a word we use up here.
```

`{word}` becomes a rare word the player used.

Say hello in the chat. He already answers.

## 4. Teach a topic only your game has

Nobody taught the package about your missing boat.

1. Next to **New**, write `MissingBoat` and add it.
2. In **What players say**, write about 30 ways to ask about it, one per line. Different words help more than the same sentence turned around. You can paste these:

```
what happened to the boat
any news about the marigold
did you see a boat leave that night
who was on board
i'm looking for my brother's boat
why did the light go out
where is the marigold
did they find the boat
is the crew alive
the missing boat
tell me about the marigold
when did the boat leave
was there a storm that night
my brother was on that boat
how many people were on the boat
do you know who took the boat
what time did the marigold go out
did the boat sink
have you heard from the crew
someone said a boat went missing
who was the captain
where did they sail to
was the light on when they left
why did nobody look for them
the marigold never came back
i want to know about the boat
is it true the light was off
what did you see that night
was anyone rescued
can you help me find the crew
```

3. In **What the character says**, add his lines:

```
The Marigold went out at nine. The light went out at ten. Do you want to know which one I noticed first?
Four on board. I count them every night. It's still four.
```

4. Open the first line and fill in the answers to his question:
   - **If Yes**: `The quiet. You notice the quiet before the dark.`
   - **If No**: `Good. Then sleep well tonight.`
5. Press **Train**. It takes a few seconds.

Ask him "is there any word on the marigold?". It is not in your list, and he should still understand.

## 5. Lines for one word

Add another line to `MissingBoat`, and write `brother, sister` in **When**:

```
Your family? Then sit. This takes longer.
```

This line comes first when the message has one of those words.

## 6. Let him go on

"Four on board. I count them every night. It's still four." The next thing a player types is "why four?" or "who are they?". Open the line, add two **Follow Ups**, and write what he says then:

| When | Text |
|---|---|
| `who?, names` | `Two brothers, a cook and the one I taught to swim.` |
| `why?, count` | `Because one night I might count five.` |

`who?` stands for every way of asking who. Then add the topic **About the last line** for the questions you did not think of. Its lines must fit after anything he says: `Ask the fog. It was there.` for `why?`, and `As sure as the tide.` for `really?`.

## 7. Give him things to know, and something to ask

Players ask about anything, at any moment. Add the topic **People and things they know**:

| When | Text |
|---|---|
| `cook + who?/name` | `Old Berta. She salted the soup twice, once for her and once for the sea.` |
| `cook + where?` | `On the Marigold, with the good spoon.` |
| `cook` | `Don't tell her I said it, but I miss the soup.` |
| `light/lamp + why?/how?/out` | `It doesn't go out alone. I've asked it.` |

`cook + where?` needs the word and the question. `who?/name` needs one of them. The line with only `cook` is for everything else about her.

Then add **Questions they ask**. He asks one of them after an answer, when nobody has asked him anything back. Write `Did you ever sail at night?`, and in its **Follow Ups**:

| When | Text |
|---|---|
| `yes/once` | `Then you know. The water talks more when it can't see you.` |
| `no/not/never` | `Keep it that way. The day has enough waves.` |
| `back?` | `Once. I came back to the wrong pier and stayed.` |
| `*` | `Hm. The sea says that too, in winter.` |

`*` is for any other answer, so write something that suits all of them. `back?` is "and you?". Five or six questions keep a talk alive for a long time.

## 8. Teach what he missed

Talk to him for a few minutes, the way a player would: in a hurry, with typos, about anything. Every message he did not understand goes to a list in the window. Choose the topic it belongs to and teach it with one click. Train again when you are done.

This step makes more difference than any setting. Ask somebody else to do it too. You already know what he can answer, and they don't.

## 9. Put him in a scene

1. Create an empty object and add **Pocket NPC > Character Chat**. Choose `Keeper`.
2. Connect the **On Submit** (or **On End Edit**) event of your input field to `CharacterChat.Send`. Choose it under **Dynamic string**, so it gets what the player typed.
3. Connect **On Reply** to the `text` of your text object, also under **Dynamic string**.
4. Connect **On Needs Help** to a plain text, away from his voice. It is used when a message sounds like the player may hurt themselves.

To make something happen in the game when he talks about a topic, use a little code:

```csharp
using PocketNpc;
using UnityEngine;

public class Lighthouse : MonoBehaviour
{
    [SerializeField] CharacterChat chat;
    [SerializeField] GameObject oldMap;

    void Start() => chat.onReply.AddListener(_ =>
    {
        if (chat.LastReply.topic == "MissingBoat") oldMap.SetActive(true);
    });
}
```

He will sometimes read the wrong topic, so do not hang the only way forward on one message. Give the player a second way.

## When something is off

| What you see | What to do |
|---|---|
| He says he does not understand too often | Teach the messages of the list. Then try a lower **Sure Enough**, such as 0.1 |
| He answers about the wrong thing | Add phrases to the right topic with the words he got wrong. Or try a higher **Sure Enough**, such as 0.2 |
| He keeps going back to the last topic | Lower **Stays On Topic**. 1 turns it off |
| The window says "You changed phrases" | Press **Train** |
| He understands, but has nothing to say | The topic has no lines. `Reply.missingTopic` tells which one |
