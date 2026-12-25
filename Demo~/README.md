# The demo

Pip, a dragon who lives in your pocket, in a web page: https://aluisiodev.github.io/pocket-npc/

The page runs the package's own C# (`Runtime/`) in the browser, without Unity and without a server. `Tests~/UnityStandIns.cs` takes the place of the few parts of Unity it needs. Nothing the visitor types leaves the page.

- `wwwroot/pip.tsv`: his lines. Topic, mood, English, Portuguese and, sometimes, the words that call the line.
- `phrases.tsv`: the topics he was taught, the same way you teach yours.
- `wwwroot/topics.tsv`: how the page calls each topic.

To run it here (.NET 8 and Python):

```
cd Tests~ && dotnet run -c Release -- demo
cd ../Demo~ && dotnet publish -c Release -o bin/page
python3 -m http.server -d bin/page/wwwroot
```

The fonts, DotGothic16 and Workbench, are under the SIL Open Font License (`wwwroot/LICENSE-OFL.txt`). Everything else is MIT.
