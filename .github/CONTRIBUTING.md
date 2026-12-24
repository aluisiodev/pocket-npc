# Contributing

Thank you for looking. The most useful things, in order:

1. **Messages it got wrong.** Open an issue with the message, the topic you expected and what came back. Only send messages you wrote or may share, without names, addresses or anything about a real person.
2. **Phrases.** One per line in `Phrases~/topics.tsv`: topic, language, phrase, separated by tabs. Ten phrases with different words are worth more than fifty that look alike.
3. **Test messages written by somebody else.** Every test here has the same author as the phrases. Yours are worth more. Put them in `Tests~/data`, and do not add the same ones to `Phrases~`.
4. **Another language.** Open an issue first, so we can agree on the topics.

## Where the phrases come from

All phrases and test messages were written for this project. None came from players, private chats, social networks or other datasets. Please keep it that way: do not send text you copied from somewhere, even if it is public.

Slurs are left out. Common swear words are in, because players use them.

## Before a pull request

You need the .NET SDK, version 8 or newer. Unity is not needed. The checks made inside Unity before a release are in `Tests~/Unity`.

```
cd Tests~
dotnet run -c Release
```

If you changed phrases, the model or the way messages are read, repeat the measurements too, and send the files that changed:

```
dotnet run -c Release -- measure
```

## Rules about death and danger

`Runtime/Rules.cs` decides who gets condolences and who gets the help message. A mistake here reaches somebody on a bad day, so these changes ask for more care:

- Add the message to `Tests~/rules.tsv`, and also one that looks like it but means something else.
- When in doubt, show the help message. Showing it by mistake costs little.
- `Tests~/rules-unseen.tsv` is there to show how the rules do on something new. Do not change a rule to fix one of its lines.
