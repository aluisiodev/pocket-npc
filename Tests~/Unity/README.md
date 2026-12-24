# Checks inside Unity

These are run by hand before a release, on Unity 2021.3 and 6.

1. Make an empty project and add the package by its git URL.
2. Copy `PocketNpcCheck.cs` and `PocketNpcWindowCheck.cs` to `Assets/Editor`, `TalkTest.cs` and `GifTake.cs` to `Assets`, and `talk.txt` to the project folder.
3. Run Unity with `-batchmode -quit -projectPath <project> -executeMethod` and, in this order: `PocketNpcCheck.ImportSample`, `PocketNpcCheck.TalkInEditor`, `PocketNpcCheck.BuildMono`, `PocketNpcCheck.BuildIl2cpp`.
4. Run `PocketNpcWindowCheck.Window` without `-batchmode` and `-quit`. It opens the window, trains and closes.
5. Run each build with `-talk talk.txt out.txt`. `editor.txt` and every `out.txt` must be the same as `expected.txt`.

Lines that start with `CHECK` in the log tell the results. `-gif <folder>` makes a build type a short talk by itself and save every frame.
