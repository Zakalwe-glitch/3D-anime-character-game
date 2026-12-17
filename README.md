# AnimeStudio

An original 3D anime-style character creator and pose studio, built in Unity 6 (URP) and running natively on Apple Silicon Macs. Personal sandbox project.

- **Setup:** [SETUP.md](SETUP.md)
- **Architecture and roadmap:** [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)
- **Coding rules (also read by Claude Code):** [CLAUDE.md](CLAUDE.md)

## Status
Step 1, foundation: a character standing on a stage that you can orbit around. Next: character creator sliders, PNG character cards, studio pose mode.

## Layout
```
Assets/_Project/
  Scripts/Core/          bootstrap, actor rig, mannequin, event channels, thermal cap
  Scripts/Data/          CharacterProfileData
  Scripts/Studio/        StudioOrbitCamera
  Scripts/UI/            controls hint overlay
  Scripts/Editor/        AnimeStudio menu (project setup, test scene builder)
  Scripts/Integrations/  VRM loader (UniVRM)
Assets/StreamingAssets/Models/   drop .vrm files here for runtime loading
Packages/manifest.json           URP, Input System, UniVRM
```
