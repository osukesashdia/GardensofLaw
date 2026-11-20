# Garden of Laws: Level 1 (Flower)

## Install (Unity 6.3 LTS)
1. Unzip and drag the `GardenOfLaws` folder into your project's `Assets` folder.
2. Wait for Unity to compile (spinner at bottom-right). The Console should show no red errors.
3. In the top menu, click **Garden of Laws > Create Level 1 Scene**.
4. Press **Play**. Set the Game view to **Full HD (1920x1080)** or **16:9** for the intended layout.

## Folder
- `Scripts/Core`: reusable parts for all levels (Lumi drawing, Kepler, Book of Laws, MiniPy, palette, UI helpers)
- `Scripts/Level1/Level1Game.cs`: Level 1 steps and hint texts
- `Editor/GardenMenu.cs`: the menu that builds the scene

## Things the team can safely change
- Colours: `Scripts/Core/Palette.cs`
- Kepler's texts and step instructions: search for `kepler.Say`, `kepler.Ask` and `instrText.text` in `Level1Game.cs`
- Hint timing, wind order and test values: select the `Level1_Flower` object in the scene and edit them in the Inspector
