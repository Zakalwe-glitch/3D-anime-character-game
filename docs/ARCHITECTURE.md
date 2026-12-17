# Architecture & Milestones

## Milestones

### Step 1 — Foundation (this PR)
- [x] Unity 6 + URP project scaffold for Apple Silicon, `.gitignore`, Git LFS rules
- [x] Assembly layout (`AnimeStudio.Runtime`, `.Editor`, `.Integrations.VRM`)
- [x] `SceneBootstrap`: stage, lights, orbit camera, one actor
- [x] `StudioOrbitCamera`: orbit / pan / zoom tuned for trackpad and mouse
- [x] `ActorRig`: humanoid bone cache, focus point, relaxed arm pose
- [x] `ProceduralMannequinBuilder`: placeholder humanoid with a runtime Avatar
- [x] `VrmFileModelProvider`: load any `.vrm` from `StreamingAssets/Models/`
- [x] `MacThermalOptimizer`, `EventChannelSO<T>`, `CharacterProfileData` contract
- [x] Editor menu: `AnimeStudio > 1. Configure Project`, `AnimeStudio > 2. Build Test Stage Scene`

### Step 2 — Character creator
- `CharacterCustomizer` applies `CharacterProfileData` to an `ActorRig`.
- `BoneScaleDriver`: body sliders (`heightScale`, `shoulderWidth`, `hipWidth`, `legLength`, ...) as bone scale/offset overrides.
- `BlendshapeDriver`: face sliders (`eyeSize`, `jawWidth`, ...) mapped to blendshape keys through a `BlendshapeMapSO` per base model.
- `EquipmentItemSO` + `WardrobeController`: hair, outfit, accessory swaps.
- `MaterialColorDriver`: colour slots via `MaterialPropertyBlock`.
- Creator UI (UI Toolkit) talks to the customizer only through event channels.

### Step 3 — PNG character cards
- `CharacterCardIO`: save a thumbnail PNG with the profile embedded; load it back. Format below.
- `CardBrowser` UI: grid of cards from the user's cards folder (`Application.persistentDataPath/Cards`).

### Step 4 — Studio pose mode
- `StudioSceneData`: actors (profile + pose), props, lights, camera.
- `StudioPoseController`: FK rotation gizmos and IK handles (hands, feet, look target) per actor, e.g. `actorA_Target`.
- Pose presets as `PosePresetSO`, multi-actor placement, props and lights, scene save/load (JSON).

### Later
- Runtime content loader (Addressables / AssetBundles) for user-made outfits, hair and props.
- Animation layer: Animator state machines driven by event channels; `interactionSpeed` parameters.
- Secondary physics scaling (spring bones) and multi-actor IK anchors.

---

## Actor model sources
`SceneBootstrap` picks the first available:
1. `actorPrefab` — a model prefab imported into `Assets/` (e.g. drag a `.vrm` into the project; UniVRM creates a prefab).
2. `ActorModelProvider` on the same GameObject — `VrmFileModelProvider` loads `StreamingAssets/Models/*.vrm` at runtime.
3. `ProceduralMannequinBuilder` — always-available placeholder.

All three end up as an `ActorRig`; later systems only talk to `ActorRig`.

Recommended base models: original characters made in **VRoid Studio** (free, exports VRM) or any VRM whose licence allows modification. Keep third-party model files out of git unless their licence permits redistribution.

---

## Data contracts

### `CharacterProfileData` (`AnimeStudio.Data`)
- `int formatVersion`, `string characterName`, `string author`, `string baseModelId`
- `BodyProportionData bodyProportions` — `heightScale`, `headScale`, `neckLength`, `shoulderWidth`, `chestScale`, `waistWidth`, `hipWidth`, `armLength`, `legLength` (1 = default)
- `FaceProportionData faceProportions` — `faceWidth`, `jawWidth`, `eyeSize`, `eyeSpacing`, `eyeHeight`, `noseScale`, `mouthWidth` (0.5 = default)
- `List<BlendshapeEntry> blendshapes` (`key`, `weight`)
- `List<BoneOverrideEntry> boneOverrides` (`boneName`, `scale`, `positionOffset`)
- `List<MaterialColorEntry> materialColors` (`slotKey`, `mainColor`, `shadowColor`, `rimColor`)
- `List<string> equippedItemIds`

### AnimeStudio card format (step 3, draft)
A standard PNG (the character thumbnail) that any image viewer opens, with the profile in a private ancillary chunk inserted before `IEND`:
- Chunk type: `asPf` (ancillary, private, safe-to-copy)
- Chunk data: magic `ASCD` (4 bytes) · `uint16` card format version · `uint8` compression (1 = GZip) · payload = GZip(UTF-8 JSON of `CharacterProfileData`)
- CRC as per the PNG spec. Readers ignore unknown versions gracefully and never execute anything from a card.

---

## Toon shader property reference (URP / Metal safe)
For `MaterialPropertyBlock` / `Material.SetColor` on lilToon-style materials:
- Main texture / tint: `_MainTex`, `_Color` (URP Lit: `_BaseMap`, `_BaseColor`)
- Shadow colours: `_ShadowColor`, `_Shadow2ndColor`
- Rim: `_RimColor`
- Outline: `_OutlineColor`, `_OutlineWidth`
- Emission: `_EmissionMap`, `_EmissionColor`

VRM models loaded through UniVRM use MToon (`_Color`, `_ShadeColor`, `_RimColor`, `_OutlineColor`, `_OutlineWidth`). Step 2's `MaterialColorDriver` maps colour slots to whichever shader the model uses.
