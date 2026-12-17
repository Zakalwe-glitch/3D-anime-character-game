# AnimeStudio

An original 3D anime-style character creator and pose studio, built in Unity 6 (URP) and running natively on Apple Silicon Macs. Personal sandbox project.

- **Setup:** [SETUP.md](SETUP.md)
- **Architecture and roadmap:** [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- **Coding rules (also read by Claude Code):** [CLAUDE.md](CLAUDE.md)

## Status
- Step 1, foundation: a character standing on a stage that you can orbit around.
- Step 2, character creator: body and face sliders, hair / outfit / headwear / accessory swaps, colour slots, presets and randomize, in a UI Toolkit panel.

Next: PNG character cards, studio pose mode.

## Layout
```
Assets/_Project/
  Scripts/Core/          bootstrap, actor rig, mannequin, event channels, thermal cap
  Scripts/Data/          CharacterProfileData, slider ranges, ScriptableObject definitions (items, colour slots, presets)
  Scripts/Customization/ CharacterCustomizer + bone, blendshape, colour and wardrobe drivers
  Scripts/Studio/        StudioOrbitCamera
  Scripts/UI/            character creator panel, controls hint overlay
  Scripts/Editor/        AnimeStudio menu (project setup, starter content, scene builders)
  Scripts/Integrations/  VRM loader (UniVRM)
Assets/StreamingAssets/Models/   drop .vrm files here for runtime loading
Packages/manifest.json           URP, Input System, UniVRM
```
