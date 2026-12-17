using System.Collections.Generic;
using System.IO;
using AnimeStudio.Core;
using AnimeStudio.Core.Events;
using AnimeStudio.Customization;
using AnimeStudio.Data;
using AnimeStudio.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace AnimeStudio.EditorTools
{
    /// <summary>
    /// Builds the character creator's assets and scene through Unity's API:
    ///   AnimeStudio > 3. Build Starter Content          (event channels, colour slots, items, presets, catalog)
    ///   AnimeStudio > 4. Build Character Creator Scene  (creates and opens Scenes/CharacterCreator.unity)
    /// Safe to run again: existing assets are updated in place, so references survive.
    /// Starter items are primitive placeholders sized for the mannequin; real hair and
    /// outfits are new EquipmentItemSO assets pointing at prefabs.
    /// </summary>
    public static class CharacterCreatorSetupMenu
    {
        private const string ScriptableObjectsFolder = "Assets/_Project/ScriptableObjects";
        private const string EventsFolder = ScriptableObjectsFolder + "/Events";
        private const string CustomizationFolder = ScriptableObjectsFolder + "/Customization";
        private const string ColorSlotsFolder = CustomizationFolder + "/ColorSlots";
        private const string ItemsFolder = CustomizationFolder + "/Items";
        private const string PresetsFolder = CustomizationFolder + "/Presets";
        private const string UiSettingsFolder = "Assets/_Project/Settings/UI";
        private const string ScenesFolder = "Assets/_Project/Scenes";

        private const string CatalogPath = CustomizationFolder + "/CustomizationCatalog.asset";
        private const string BlendshapeMapPath = CustomizationFolder + "/DefaultBlendshapeMap.asset";
        private const string ThemePath = UiSettingsFolder + "/AnimeStudioRuntimeTheme.tss";
        private const string PanelSettingsPath = UiSettingsFolder + "/AnimeStudioPanelSettings.asset";
        private const string CreatorScenePath = ScenesFolder + "/CharacterCreator.unity";

        private const string SkinSlotKey = "skin";
        private const string HairSlotKey = "hair";
        private const string EyesSlotKey = "eyes";
        private const string OutfitSlotKey = "outfit";
        private const string AccessorySlotKey = "accessory";

        private sealed class StarterContent
        {
            public ActorEventChannelSO actorSpawnedChannel;
            public ProfileChangeEventChannelSO profileChangedChannel;
            public CharacterProfileEventChannelSO profileLoadChannel;
            public CharacterProfileEventChannelSO activeProfileChannel;
            public CustomizationCatalogSO catalog;
            public CharacterPresetSO startingPreset;
        }

        [MenuItem("AnimeStudio/3. Build Starter Content", priority = 3)]
        public static void BuildStarterContentMenu()
        {
            BuildStarterContent();
            Debug.Log("[AnimeStudio] Starter content written to " + CustomizationFolder + ".");
        }

        [MenuItem("AnimeStudio/4. Build Character Creator Scene", priority = 4)]
        public static void BuildCharacterCreatorScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline == null)
            {
                ProjectSetupMenu.ConfigureProject();
            }

            // Create the scene first: NewScene(Single) unloads unused assets, which would destroy the
            // content objects loaded below and leave every asset reference in the saved scene empty.
            ProjectSetupMenu.EnsureFolder(ScenesFolder);
            Scene creatorScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            StarterContent content = BuildStarterContent();
            PanelSettings panelSettings = EnsurePanelSettings();

            GameObject bootstrapObject = ProjectSetupMenu.CreateStageBootstrap();
            SetReference(bootstrapObject.GetComponent<SceneBootstrap>(), "actorSpawnedChannel", content.actorSpawnedChannel);

            CharacterCustomizer customizer = bootstrapObject.AddComponent<CharacterCustomizer>();
            SetReference(customizer, "catalog", content.catalog);
            SetReference(customizer, "startingPreset", content.startingPreset);
            SetReference(customizer, "actorSpawnedChannel", content.actorSpawnedChannel);
            SetReference(customizer, "profileChangedChannel", content.profileChangedChannel);
            SetReference(customizer, "profileLoadChannel", content.profileLoadChannel);
            SetReference(customizer, "activeProfileChannel", content.activeProfileChannel);

            var interfaceObject = new GameObject("CharacterCreatorUI");
            UIDocument uiDocument = interfaceObject.AddComponent<UIDocument>();
            uiDocument.panelSettings = panelSettings;
            // The setter alone is not always serialized into the saved scene, so write the field too.
            SetReference(uiDocument, "m_PanelSettings", panelSettings);
            CharacterCreatorView creatorView = interfaceObject.AddComponent<CharacterCreatorView>();
            SetReference(creatorView, "uiDocument", uiDocument);
            SetReference(creatorView, "catalog", content.catalog);
            SetReference(creatorView, "activeProfileChannel", content.activeProfileChannel);
            SetReference(creatorView, "profileChangedChannel", content.profileChangedChannel);
            SetReference(creatorView, "profileLoadChannel", content.profileLoadChannel);

            EditorSceneManager.SaveScene(creatorScene, CreatorScenePath);
            ProjectSetupMenu.AddSceneToBuildSettings(CreatorScenePath);
            Debug.Log("[AnimeStudio] Character creator saved to " + CreatorScenePath + ". Press Play.");
        }

        // ------------------------------------------------------------ content

        private static StarterContent BuildStarterContent()
        {
            ProjectSetupMenu.EnsureFolder(EventsFolder);
            ProjectSetupMenu.EnsureFolder(ColorSlotsFolder);
            ProjectSetupMenu.EnsureFolder(ItemsFolder);
            ProjectSetupMenu.EnsureFolder(PresetsFolder);

            var content = new StarterContent
            {
                actorSpawnedChannel = LoadOrCreate<ActorEventChannelSO>(EventsFolder + "/ActorSpawnedChannel.asset"),
                profileChangedChannel = LoadOrCreate<ProfileChangeEventChannelSO>(EventsFolder + "/ProfileChangedChannel.asset"),
                profileLoadChannel = LoadOrCreate<CharacterProfileEventChannelSO>(EventsFolder + "/ProfileLoadChannel.asset"),
                activeProfileChannel = LoadOrCreate<CharacterProfileEventChannelSO>(EventsFolder + "/ActiveProfileChannel.asset")
            };

            List<ColorSlotDefinitionSO> colorSlots = BuildColorSlots();
            List<EquipmentItemSO> items = BuildItems();
            List<CharacterPresetSO> presets = BuildPresets();
            BlendshapeMapSO blendshapeMap = LoadOrCreate<BlendshapeMapSO>(BlendshapeMapPath);

            content.catalog = LoadOrCreate<CustomizationCatalogSO>(CatalogPath);
            content.catalog.Configure(items, colorSlots, presets, new List<BlendshapeMapSO> { blendshapeMap });
            EditorUtility.SetDirty(content.catalog);
            content.startingPreset = presets[0];

            AssetDatabase.SaveAssets();
            return content;
        }

        private static List<ColorSlotDefinitionSO> BuildColorSlots()
        {
            return new List<ColorSlotDefinitionSO>
            {
                ColorSlot(SkinSlotKey, "Skin", Rgb(255, 228, 210), new[] { "SKIN" },
                    Rgb(255, 236, 222), Rgb(255, 224, 200), Rgb(240, 200, 170), Rgb(214, 164, 128), Rgb(170, 120, 88), Rgb(120, 82, 60)),
                ColorSlot(HairSlotKey, "Hair", Rgb(92, 60, 44), new[] { "HAIR" },
                    Rgb(30, 28, 34), Rgb(92, 60, 44), Rgb(160, 110, 70), Rgb(240, 214, 150), Rgb(220, 220, 230),
                    Rgb(250, 160, 190), Rgb(90, 130, 230), Rgb(200, 60, 70), Rgb(80, 180, 160)),
                ColorSlot(EyesSlotKey, "Eyes", Rgb(70, 110, 190), new[] { "EyeIris", "Iris" },
                    Rgb(70, 110, 190), Rgb(110, 70, 50), Rgb(60, 150, 100), Rgb(150, 80, 190), Rgb(200, 60, 70), Rgb(230, 180, 60)),
                ColorSlot(OutfitSlotKey, "Outfit", Rgb(60, 70, 120), new[] { "CLOTH" },
                    Rgb(245, 245, 245), Rgb(40, 40, 48), Rgb(60, 70, 120), Rgb(170, 50, 60), Rgb(70, 130, 90),
                    Rgb(240, 190, 80), Rgb(150, 120, 200), Rgb(250, 170, 190)),
                ColorSlot(AccessorySlotKey, "Accessories", Rgb(200, 60, 70), new[] { "ACCESSORY" },
                    Rgb(200, 60, 70), Rgb(40, 40, 48), Rgb(245, 245, 245), Rgb(240, 190, 80), Rgb(90, 130, 230))
            };
        }

        private static List<EquipmentItemSO> BuildItems()
        {
            // Offsets are in actor-aligned axes from the bone (X right, Y up, Z forward), sized for the mannequin.
            EquipmentPart HairCap() => Part(PlaceholderShape.Sphere, HumanBodyBones.Head, V(0f, 0.14f, -0.02f), V(0.25f, 0.23f, 0.25f));

            var items = new List<EquipmentItemSO>
            {
                Item("hair_short_bob", "Short bob", EquipmentSlot.Hair, HairSlotKey, Rgb(92, 60, 44),
                    HairCap(),
                    Part(PlaceholderShape.Sphere, HumanBodyBones.Head, V(0f, 0.08f, -0.04f), V(0.27f, 0.2f, 0.24f))),
                Item("hair_long_straight", "Long straight", EquipmentSlot.Hair, HairSlotKey, Rgb(30, 28, 34),
                    HairCap(),
                    Part(PlaceholderShape.Cube, HumanBodyBones.Head, V(0f, -0.04f, -0.075f), V(0.24f, 0.34f, 0.07f))),
                Item("hair_twin_tails", "Twin tails", EquipmentSlot.Hair, HairSlotKey, Rgb(250, 160, 190),
                    HairCap(),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Head, V(-0.14f, 0f, -0.04f), V(0.07f, 0.15f, 0.07f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Head, V(0.14f, 0f, -0.04f), V(0.07f, 0.15f, 0.07f))),
                Item("hair_ponytail", "Ponytail", EquipmentSlot.Hair, HairSlotKey, Rgb(160, 110, 70),
                    HairCap(),
                    Part(PlaceholderShape.Sphere, HumanBodyBones.Head, V(0f, 0.12f, -0.13f), V(0.06f, 0.06f, 0.06f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Head, V(0f, -0.02f, -0.15f), V(0.08f, 0.14f, 0.08f), V(15f, 0f, 0f))),

                Item("outfit_tee", "T-shirt", EquipmentSlot.Outfit, OutfitSlotKey, Rgb(60, 70, 120),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Chest, V(0f, 0.1f, 0f), V(0.215f, 0.12f, 0.205f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Spine, V(0f, 0.06f, 0f), V(0.2f, 0.08f, 0.19f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.LeftUpperArm, V(-0.05f, 0f, 0f), V(0.09f, 0.06f, 0.09f), V(0f, 0f, 90f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.RightUpperArm, V(0.05f, 0f, 0f), V(0.09f, 0.06f, 0.09f), V(0f, 0f, 90f))),
                Item("outfit_hoodie", "Hoodie", EquipmentSlot.Outfit, OutfitSlotKey, Rgb(70, 130, 90),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Chest, V(0f, 0.1f, 0f), V(0.225f, 0.13f, 0.215f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Spine, V(0f, 0.04f, 0f), V(0.21f, 0.1f, 0.2f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.LeftUpperArm, V(-0.12f, 0f, 0f), V(0.085f, 0.13f, 0.085f), V(0f, 0f, 90f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.RightUpperArm, V(0.12f, 0f, 0f), V(0.085f, 0.13f, 0.085f), V(0f, 0f, 90f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.LeftLowerArm, V(-0.11f, 0f, 0f), V(0.075f, 0.12f, 0.075f), V(0f, 0f, 90f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.RightLowerArm, V(0.11f, 0f, 0f), V(0.075f, 0.12f, 0.075f), V(0f, 0f, 90f))),
                Item("outfit_dress", "Dress", EquipmentSlot.Outfit, OutfitSlotKey, Rgb(150, 120, 200),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Chest, V(0f, 0.1f, 0f), V(0.21f, 0.12f, 0.2f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Spine, V(0f, 0.05f, 0f), V(0.19f, 0.09f, 0.18f)),
                    Part(PlaceholderShape.Cylinder, HumanBodyBones.Hips, V(0f, -0.12f, 0f), V(0.3f, 0.16f, 0.27f))),
                Item("outfit_tracksuit", "Tracksuit", EquipmentSlot.Outfit, OutfitSlotKey, Rgb(40, 40, 48),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Chest, V(0f, 0.1f, 0f), V(0.22f, 0.125f, 0.21f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Spine, V(0f, 0.04f, 0f), V(0.205f, 0.1f, 0.195f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.Hips, V(0f, 0f, 0f), V(0.21f, 0.12f, 0.2f), V(0f, 0f, 90f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.LeftUpperLeg, V(0f, -0.19f, 0f), V(0.125f, 0.2f, 0.125f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.RightUpperLeg, V(0f, -0.19f, 0f), V(0.125f, 0.2f, 0.125f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.LeftLowerLeg, V(0f, -0.19f, 0f), V(0.1f, 0.2f, 0.1f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.RightLowerLeg, V(0f, -0.19f, 0f), V(0.1f, 0.2f, 0.1f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.LeftUpperArm, V(-0.12f, 0f, 0f), V(0.085f, 0.13f, 0.085f), V(0f, 0f, 90f)),
                    Part(PlaceholderShape.Capsule, HumanBodyBones.RightUpperArm, V(0.12f, 0f, 0f), V(0.085f, 0.13f, 0.085f), V(0f, 0f, 90f))),

                Item("headwear_beret", "Beret", EquipmentSlot.Headwear, AccessorySlotKey, Rgb(200, 60, 70),
                    Part(PlaceholderShape.Sphere, HumanBodyBones.Head, V(0.02f, 0.235f, -0.01f), V(0.25f, 0.07f, 0.25f), V(-10f, 0f, -12f))),
                Item("headwear_headband", "Headband", EquipmentSlot.Headwear, AccessorySlotKey, Rgb(245, 245, 245),
                    Part(PlaceholderShape.Cylinder, HumanBodyBones.Head, V(0f, 0.17f, -0.01f), V(0.258f, 0.012f, 0.258f), V(-12f, 0f, 0f))),

                Item("accessory_glasses", "Round glasses", EquipmentSlot.Accessory, AccessorySlotKey, Rgb(40, 40, 48),
                    Part(PlaceholderShape.Cylinder, HumanBodyBones.Head, V(-0.042f, 0.12f, 0.135f), V(0.05f, 0.003f, 0.05f), V(90f, 0f, 0f)),
                    Part(PlaceholderShape.Cylinder, HumanBodyBones.Head, V(0.042f, 0.12f, 0.135f), V(0.05f, 0.003f, 0.05f), V(90f, 0f, 0f)),
                    Part(PlaceholderShape.Cube, HumanBodyBones.Head, V(0f, 0.124f, 0.135f), V(0.035f, 0.005f, 0.005f))),
                Item("accessory_scarf", "Scarf", EquipmentSlot.Accessory, AccessorySlotKey, Rgb(200, 60, 70),
                    Part(PlaceholderShape.Cylinder, HumanBodyBones.Neck, V(0f, 0.01f, 0.005f), V(0.17f, 0.035f, 0.16f)),
                    Part(PlaceholderShape.Cube, HumanBodyBones.Neck, V(0.04f, -0.08f, 0.075f), V(0.05f, 0.14f, 0.015f), V(-8f, 0f, 6f)))
            };
            return items;
        }

        private static List<CharacterPresetSO> BuildPresets()
        {
            var classicProfile = new CharacterProfileData { characterName = "Classic" };
            classicProfile.equippedItemIds.Add("hair_short_bob");
            classicProfile.equippedItemIds.Add("outfit_tee");
            AddColor(classicProfile, SkinSlotKey, Rgb(255, 228, 210));
            AddColor(classicProfile, HairSlotKey, Rgb(92, 60, 44));
            AddColor(classicProfile, EyesSlotKey, Rgb(70, 110, 190));
            AddColor(classicProfile, OutfitSlotKey, Rgb(60, 70, 120));

            var tallProfile = new CharacterProfileData { characterName = "Tall" };
            tallProfile.bodyProportions.heightScale = 1.1f;
            tallProfile.bodyProportions.legLength = 1.1f;
            tallProfile.bodyProportions.shoulderWidth = 1.08f;
            tallProfile.bodyProportions.headScale = 0.95f;
            tallProfile.faceProportions.eyeSize = 0.4f;
            tallProfile.faceProportions.jawWidth = 0.6f;
            tallProfile.equippedItemIds.Add("hair_long_straight");
            tallProfile.equippedItemIds.Add("outfit_hoodie");
            tallProfile.equippedItemIds.Add("accessory_glasses");
            AddColor(tallProfile, SkinSlotKey, Rgb(240, 200, 170));
            AddColor(tallProfile, HairSlotKey, Rgb(30, 28, 34));
            AddColor(tallProfile, EyesSlotKey, Rgb(110, 70, 50));
            AddColor(tallProfile, OutfitSlotKey, Rgb(70, 130, 90));
            AddColor(tallProfile, AccessorySlotKey, Rgb(40, 40, 48));

            var petiteProfile = new CharacterProfileData { characterName = "Petite" };
            petiteProfile.bodyProportions.heightScale = 0.9f;
            petiteProfile.bodyProportions.headScale = 1.1f;
            petiteProfile.bodyProportions.legLength = 0.95f;
            petiteProfile.faceProportions.eyeSize = 0.75f;
            petiteProfile.faceProportions.faceWidth = 0.4f;
            petiteProfile.equippedItemIds.Add("hair_twin_tails");
            petiteProfile.equippedItemIds.Add("outfit_dress");
            petiteProfile.equippedItemIds.Add("headwear_beret");
            AddColor(petiteProfile, SkinSlotKey, Rgb(255, 236, 222));
            AddColor(petiteProfile, HairSlotKey, Rgb(250, 160, 190));
            AddColor(petiteProfile, EyesSlotKey, Rgb(150, 80, 190));
            AddColor(petiteProfile, OutfitSlotKey, Rgb(150, 120, 200));
            AddColor(petiteProfile, AccessorySlotKey, Rgb(200, 60, 70));

            return new List<CharacterPresetSO>
            {
                Preset("preset_classic", "Classic", classicProfile),
                Preset("preset_tall", "Tall", tallProfile),
                Preset("preset_petite", "Petite", petiteProfile)
            };
        }

        // ------------------------------------------------------------- UI setup

        private static PanelSettings EnsurePanelSettings()
        {
            ProjectSetupMenu.EnsureFolder(UiSettingsFolder);

            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme == null)
            {
                // Same content as Unity's "Create > UI Toolkit > Default Runtime Theme File".
                File.WriteAllText(ThemePath, "@import url(\"unity-theme://default\");\n");
                AssetDatabase.ImportAsset(ThemePath, ImportAssetOptions.ForceSynchronousImport);
                theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            }

            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (panelSettings == null)
            {
                panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(panelSettings, PanelSettingsPath);
            }

            panelSettings.themeStyleSheet = theme;
            panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panelSettings.referenceResolution = new Vector2Int(1600, 1000);
            panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panelSettings.match = 0.5f;
            EditorUtility.SetDirty(panelSettings);
            AssetDatabase.SaveAssets();

            if (theme == null)
            {
                Debug.LogWarning("[AnimeStudio] Could not create the UI theme. Create one with " +
                                 "Assets > Create > UI Toolkit > Default Runtime Theme File and assign it to " + PanelSettingsPath);
            }
            return panelSettings;
        }

        // -------------------------------------------------------------- helpers

        private static T LoadOrCreate<T>(string assetPath) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, assetPath);
            return asset;
        }

        private static ColorSlotDefinitionSO ColorSlot(string slotKey, string displayName, Color defaultColor,
            string[] keywords, params Color[] swatches)
        {
            var colorSlot = LoadOrCreate<ColorSlotDefinitionSO>(ColorSlotsFolder + "/ColorSlot_" + slotKey + ".asset");
            colorSlot.Configure(slotKey, displayName, defaultColor, new List<string>(keywords), new List<Color>(swatches));
            EditorUtility.SetDirty(colorSlot);
            return colorSlot;
        }

        private static EquipmentItemSO Item(string itemId, string displayName, EquipmentSlot slot, string colorSlotKey,
            Color defaultColor, params EquipmentPart[] parts)
        {
            var item = LoadOrCreate<EquipmentItemSO>(ItemsFolder + "/" + itemId + ".asset");
            item.Configure(itemId, displayName, slot, colorSlotKey, defaultColor, new List<EquipmentPart>(parts));
            EditorUtility.SetDirty(item);
            return item;
        }

        private static CharacterPresetSO Preset(string presetId, string displayName, CharacterProfileData profile)
        {
            var preset = LoadOrCreate<CharacterPresetSO>(PresetsFolder + "/" + presetId + ".asset");
            preset.Configure(presetId, displayName, profile);
            EditorUtility.SetDirty(preset);
            return preset;
        }

        private static EquipmentPart Part(PlaceholderShape shape, HumanBodyBones bone, Vector3 position, Vector3 scale,
            Vector3 eulerAngles = default)
        {
            return new EquipmentPart
            {
                placeholderShape = shape,
                attachMode = EquipmentAttachMode.AttachToBone,
                attachBone = bone,
                localPosition = position,
                localEulerAngles = eulerAngles,
                localScale = scale
            };
        }

        private static void AddColor(CharacterProfileData profile, string slotKey, Color mainColor)
        {
            profile.GetOrAddMaterialColor(slotKey, mainColor, ColorSlotDefinitionSO.DeriveShadowColor(mainColor));
        }

        private static void SetReference(Object target, string fieldName, Object value)
        {
            var serializedTarget = new SerializedObject(target);
            SerializedProperty property = serializedTarget.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError("[AnimeStudio] " + target.GetType().Name + " has no serialized field '" + fieldName + "'.");
                return;
            }
            property.objectReferenceValue = value;
            serializedTarget.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        private static Color Rgb(int red, int green, int blue) => new Color(red / 255f, green / 255f, blue / 255f, 1f);
    }
}
