# The demo

The Last Lantern, an inn in a web page: https://aluisiodev.github.io/pocket-npc/

Visitors talk to Mira, the innkeeper of the sample, or to Pip, the small dragon on the counter. The guest book shows what the package understood.

The page runs the package's own C# (`Runtime/`) in the browser, without Unity and without a server. `Tests~/UnityStandIns.cs` takes the place of the few parts of Unity it needs. Nothing the visitor types leaves the page, unless the visitor ticks the box under the inn. Then what they type, and the topic it got, goes to the server of [lume-playtest](https://github.com/aluisiodev/lume-playtest), which erases the names it finds. Messages where someone may be in danger are never sent, and unticking the box deletes the rest.

- `wwwroot/mira.tsv` and `wwwroot/pip.tsv`: their lines. Topic, mood, English, Portuguese and, sometimes, what calls the line. A row that begins with `+` is a follow-up of the line above it.
- `phrases.tsv`: the topics they were taught, the same way you teach yours. Both share one model.
- `wwwroot/topics.tsv`: how the page calls each topic.
- `art/draw.py`: draws the inn and Mira.

To run it here (.NET 8 and Python):

```
cd Tests~ && dotnet run -c Release -- demo
cd ../Demo~ && dotnet publish -c Release -o bin/page
python3 -m http.server -d bin/page/wwwroot
```

The fonts, DotGothic16 and Jacquard 12, are under the SIL Open Font License (`wwwroot/LICENSE-OFL.txt`). Everything else is MIT.
