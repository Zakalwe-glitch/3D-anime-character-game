# Project Rules: AnimeStudio (original 3D anime character creator & pose studio)

An original, SFW sandbox character game in Unity. Not a clone of any existing game:
no importing, converting or reading other games' character cards, mods or assets.

## Platform
- **Dev machine:** macOS, Apple Silicon (M4 MacBook Air), Metal.
- **Engine:** Unity 6 (6000.x LTS) with URP. See `SETUP.md` for the exact version.
- **Shaders:** Never write DirectX-only HLSL or geometry shaders (`[maxvertexcount]`); they fail on Metal. Use URP Shader Graph or Metal-safe HLSL (`#pragma target 4.5` max, inverted-hull outlines). Toon material property names: see `docs/ARCHITECTURE.md`.
- **Thermal / performance:** The Air is fanless. Keep `Update`/`LateUpdate` allocation-free (no `new` collections, strings, LINQ or closures per frame). Cache component lookups.

## Architecture & coding standards
- C# 9+, explicit namespaces: `AnimeStudio.Core`, `AnimeStudio.Data`, `AnimeStudio.IO`, `AnimeStudio.Customization`, `AnimeStudio.Studio`, `AnimeStudio.UI`, `AnimeStudio.Integrations.*`.
- **Decoupled UI:** UI scripts never reference 3D character components directly. Use C# `Action` events, `UnityEvent`, or `ScriptableObject` event channels (`Core/Events/EventChannelSO`).
- **Data-driven:** `ScriptableObject` definitions for hair, outfits, accessories and presets. No hard-coded asset paths or magic strings.
- **Naming:** clean, clinical, engine-standard. Classes: `BodyMorphController`, `StudioPoseController`, `ActorRig`. Fields: `hipWidth`, `chestScale`, `interactionSpeed`, `actorA_Target`.
- **Serialization:** all character customization state serializes into one `CharacterProfileData` POCO (`Scripts/Data`).
- **Third-party packages** (e.g. UniVRM) are only referenced from `Scripts/Integrations/<Name>/` assemblies guarded by `versionDefines`, never from Core.

## Assemblies
- `AnimeStudio.Runtime` — everything under `Assets/_Project/Scripts/` except below.
- `AnimeStudio.Editor` — `Scripts/Editor/`, editor-only.
- `AnimeStudio.Integrations.VRM` — `Scripts/Integrations/VRM/`, compiles only when `com.vrmc.vrm` is installed.

## Folder structure (`Assets/_Project/`)
- `Scripts/Core/` — bootstrap, thermal manager, event channels, actor rig
- `Scripts/Data/` — `CharacterProfileData`, `StudioSceneData`, ScriptableObject definitions
- `Scripts/IO/` — `CharacterCardIO` (PNG card format), `ModContentLoader`
- `Scripts/Customization/` — `CharacterCustomizer`, blendshape and bone-scale drivers
- `Scripts/Studio/` — `StudioOrbitCamera`, `StudioPoseController`, IK/FK gizmos
- `Scripts/UI/` — decoupled UGUI / UI Toolkit controllers
- `Scripts/Editor/` — `[MenuItem]` scene/asset builders
- `Scripts/Integrations/` — optional third-party bridges
- `Prefabs/`, `ScriptableObjects/`, `Scenes/`, `Settings/`

## Editing Unity assets
- Never hand-edit `.unity`, `.prefab`, `.asset` or `.mat` YAML. Create or modify them through Unity MCP tools (if connected) or `[MenuItem]` editor scripts.
- After changing C#, check the Unity Console for compile errors before moving on.

## Reference
- `docs/ARCHITECTURE.md` — milestones, data contracts, card format, shader property names.
