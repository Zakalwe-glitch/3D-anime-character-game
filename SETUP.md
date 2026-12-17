# Setup (macOS, Apple Silicon)

## 1. Install tools
1. **Git LFS:** `brew install git-lfs && git lfs install` (once per machine).
2. **Unity Hub:** download from unity.com/download.
3. **Unity Editor:** in Hub > Installs > Install Editor, pick the newest **Unity 6.7 LTS** (version `6000.7.x`). Hub installs the Apple Silicon build automatically on an M-series Mac.
   - Modules: tick **Mac Build Support (Mono)** (and IL2CPP if offered). Nothing else is needed.
   - Any Unity 6 LTS (6000.3+) should also work; 6.7 is what this repo targets.

## 2. Clone and open
```bash
git clone https://github.com/Zakalwe-glitch/3D-anime-character-game.git
cd 3D-anime-character-game
```
In Unity Hub: **Projects > Add > Add project from disk**, choose the cloned folder, pick your 6000.7 editor if asked, then open it.

The first open takes a few minutes: Unity generates `ProjectSettings/` and `Library/`, and downloads packages (URP, Input System, UniVRM). If Unity asks to **enable the new Input System backends and restart**, click **Yes**.

If a package version in `Packages/manifest.json` doesn't match your editor, Package Manager resolves the built-in ones (URP) to the editor's version automatically. For Input System, open **Window > Package Manager** and update it if prompted.

## 3. One-time project setup
From the menu bar:
1. **AnimeStudio > 1. Configure Project (URP, Linear)** — creates the URP asset in `Assets/_Project/Settings/` and switches to linear colour.
2. **AnimeStudio > 2. Build Test Stage Scene** — creates and opens `Assets/_Project/Scenes/TestStage.unity`.

Press **Play**. You should see a grey mannequin standing on a stage.

### Character creator (step 2)
3. **AnimeStudio > 4. Build Character Creator Scene** — creates the starter content (menu item 3 does this on its own), the UI panel settings and theme, then creates and opens `Assets/_Project/Scenes/CharacterCreator.unity`.

Press **Play**. The creator panel on the left has body and face sliders, hair / outfit / headwear / accessory pickers, colour swatches with hue, saturation and brightness sliders, presets, **Randomize** and **Reset sliders**. Dragging on the panel doesn't move the camera, and typing a name doesn't trigger the F/R/H shortcuts.

The starter hair and outfits are simple primitive placeholders sized for the mannequin. On a VRM model they will sit roughly but not exactly; real items are new `EquipmentItemSO` assets (Assets > Create > AnimeStudio > Customization) pointing at prefabs.

Controls: drag to orbit, Option/Shift + drag (or middle-drag) to pan, scroll or two-finger swipe to zoom, **F** to re-frame, **R** to reset, **H** to hide the hint.

Then commit what Unity generated (including the `.meta` files and the assets the menu items created) so the project is reproducible:
```bash
git add ProjectSettings Packages Assets
git commit -m "Add Unity-generated project settings and meta files"
```

## 4. Use a real anime model (optional, recommended)
The mannequin is a placeholder. For an anime-style base model:
1. Make an original character in **VRoid Studio** (free, from vroid.com) and export it as `.vrm`, or use any VRM whose licence allows you to modify it.
2. Either:
   - **Runtime load:** put the file in `Assets/StreamingAssets/Models/` (any name, ends in `.vrm`). Press Play; it loads instead of the mannequin. These files are git-ignored by default.
   - **Prefab:** drag the `.vrm` into `Assets/`; UniVRM creates a prefab. Select `SceneBootstrap` in the scene and assign that prefab to **Actor Prefab**.

## 5. Optional: let Claude Code drive the editor (Unity MCP)
1. **Window > Package Manager > + > Add package from git URL**:
   `https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main`
2. **Window > MCP for Unity > Configure All Detected Clients**.
3. Run `claude` in the project folder. It reads `CLAUDE.md` and `.claude/settings.json`.

## Notes
- GitHub's free Git LFS quota is 1 GB storage / 1 GB monthly bandwidth. Textures and models are stored in LFS by `.gitattributes`.
- If the console shows compile errors on first open, paste them into the project thread and they will be fixed in a follow-up.
