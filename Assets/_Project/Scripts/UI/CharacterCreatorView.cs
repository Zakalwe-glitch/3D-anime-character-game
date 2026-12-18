using System.Collections.Generic;
using AnimeStudio.Core;
using AnimeStudio.Core.Events;
using AnimeStudio.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace AnimeStudio.UI
{
    /// <summary>
    /// Character creator panel (UI Toolkit, built in code). Edits the active
    /// <see cref="CharacterProfileData"/> it receives on a channel and reports
    /// each edit on another channel; it never references the actor or the
    /// customizer. Everything listed (sliders, items, colour slots, presets)
    /// comes from <see cref="ProportionRanges"/> and the catalog asset.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class CharacterCreatorView : MonoBehaviour
    {
        private const string NoneChoice = "None";
        private const float PanelWidth = 340f;

        private static readonly EquipmentSlot[] EditableSlots =
        {
            EquipmentSlot.Hair, EquipmentSlot.Outfit, EquipmentSlot.Headwear, EquipmentSlot.Accessory
        };

        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private CustomizationCatalogSO catalog;

        [Header("Event channels")]
        [SerializeField] private CharacterProfileEventChannelSO activeProfileChannel;
        [SerializeField] private ProfileChangeEventChannelSO profileChangedChannel;
        [SerializeField] private CharacterProfileEventChannelSO profileLoadChannel;

        private CharacterProfileData activeProfile;
        private VisualElement panelRoot;
        private bool interfaceBuilt;
        private readonly System.Random profileRandom = new System.Random();

        private TextField nameField;
        private DropdownField presetDropdown;
        private DropdownField modelDropdown;
        private SceneBootstrap sceneBootstrap;
        private readonly Dictionary<BodyProportion, Slider> bodySliders = new Dictionary<BodyProportion, Slider>();
        private readonly Dictionary<FaceProportion, Slider> faceSliders = new Dictionary<FaceProportion, Slider>();
        private readonly Dictionary<EquipmentSlot, DropdownField> slotDropdowns = new Dictionary<EquipmentSlot, DropdownField>();
        private readonly Dictionary<EquipmentSlot, List<string>> slotItemIds = new Dictionary<EquipmentSlot, List<string>>();
        private readonly List<ColorSlotControls> colorSlotControls = new List<ColorSlotControls>();

        private sealed class ColorSlotControls
        {
            public ColorSlotDefinitionSO definition;
            public VisualElement previewSwatch;
            public Slider hueSlider;
            public Slider saturationSlider;
            public Slider valueSlider;
        }

        private void Reset()
        {
            uiDocument = GetComponent<UIDocument>();
        }

        private void OnEnable()
        {
            if (activeProfileChannel != null) activeProfileChannel.OnRaised += HandleActiveProfile;
        }

        private void OnDisable()
        {
            if (activeProfileChannel != null) activeProfileChannel.OnRaised -= HandleActiveProfile;
            if (sceneBootstrap != null) sceneBootstrap.ModelChanged -= HandleModelChanged;
            InterfaceInputState.Reset();
        }

        private void Start()
        {
            if (uiDocument == null) uiDocument = GetComponent<UIDocument>();
            BuildInterface(uiDocument.rootVisualElement);
            if (activeProfile != null) RefreshFromProfile();
        }

        private void HandleModelChanged(string modelName)
        {
            if (modelDropdown == null) return;
            if (!string.IsNullOrEmpty(modelName)) modelDropdown.SetValueWithoutNotify(modelName);
            modelDropdown.SetEnabled(true);
        }

        private void HandleActiveProfile(CharacterProfileData profile)
        {
            activeProfile = profile;
            if (interfaceBuilt) RefreshFromProfile();
        }

        // ---------------------------------------------------------------- build

        private void BuildInterface(VisualElement documentRoot)
        {
            panelRoot = new VisualElement { name = "character-creator" };
            panelRoot.style.position = Position.Absolute;
            panelRoot.style.left = 12;
            panelRoot.style.top = 12;
            panelRoot.style.bottom = 12;
            panelRoot.style.width = PanelWidth;
            panelRoot.style.backgroundColor = new Color(0.11f, 0.12f, 0.15f, 0.92f);
            SetRadius(panelRoot.style, 8f);
            SetPadding(panelRoot.style, 8f);

            // Let the orbit camera know when the pointer belongs to the panel.
            panelRoot.RegisterCallback<PointerEnterEvent>(_ => InterfaceInputState.PointerOverInterface = true);
            panelRoot.RegisterCallback<PointerLeaveEvent>(_ => InterfaceInputState.PointerOverInterface = false);

            var titleLabel = new Label("Character Creator");
            titleLabel.style.fontSize = 18;
            titleLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleLabel.style.color = Color.white;
            titleLabel.style.marginBottom = 6;
            panelRoot.Add(titleLabel);

            var scrollView = new ScrollView(ScrollViewMode.Vertical);
            scrollView.style.flexGrow = 1;
            panelRoot.Add(scrollView);

            scrollView.Add(BuildCharacterSection());
            scrollView.Add(BuildBodySection());
            scrollView.Add(BuildFaceSection());
            scrollView.Add(BuildWardrobeSection());
            scrollView.Add(BuildColorSection());

            documentRoot.Add(panelRoot);
            interfaceBuilt = true;
        }

        private Foldout BuildCharacterSection()
        {
            Foldout section = CreateSection("Character");

            // The model picker talks to the scene bootstrap, which owns the actor; the rest of
            // the panel still only edits the profile.
            sceneBootstrap = FindFirstObjectByType<SceneBootstrap>();
            if (sceneBootstrap != null)
            {
                var modelNames = new List<string>(sceneBootstrap.AvailableModels);
                if (modelNames.Count > 1)
                {
                    int currentIndex = Mathf.Max(0, modelNames.IndexOf(sceneBootstrap.CurrentModelName ?? string.Empty));
                    modelDropdown = new DropdownField("Model", modelNames, currentIndex);
                    modelDropdown.SetEnabled(!sceneBootstrap.IsLoadingModel);
                    modelDropdown.RegisterValueChangedCallback(changeEvent =>
                    {
                        if (changeEvent.newValue == sceneBootstrap.CurrentModelName) return;
                        modelDropdown.SetEnabled(false);
                        sceneBootstrap.SwitchModel(changeEvent.newValue);
                    });
                    sceneBootstrap.ModelChanged += HandleModelChanged;
                    section.Add(modelDropdown);
                }
            }

            nameField = new TextField("Name") { maxLength = 48 };
            nameField.RegisterValueChangedCallback(changeEvent =>
            {
                if (activeProfile == null) return;
                activeProfile.characterName = changeEvent.newValue;
                RaiseChanged(ProfileChangeScope.Identity);
            });
            nameField.RegisterCallback<FocusInEvent>(_ => InterfaceInputState.KeyboardCapturedByInterface = true);
            nameField.RegisterCallback<FocusOutEvent>(_ => InterfaceInputState.KeyboardCapturedByInterface = false);
            section.Add(nameField);

            var presetNames = new List<string>();
            if (catalog != null)
            {
                foreach (CharacterPresetSO preset in catalog.Presets)
                {
                    if (preset != null) presetNames.Add(preset.DisplayName);
                }
            }
            if (presetNames.Count > 0)
            {
                presetDropdown = new DropdownField("Preset", presetNames, 0);
                section.Add(presetDropdown);
            }

            var buttonRow = CreateRow();
            if (presetDropdown != null) buttonRow.Add(CreateButton("Load preset", LoadSelectedPreset));
            buttonRow.Add(CreateButton("Randomize", RandomizeProfile));
            buttonRow.Add(CreateButton("Reset sliders", ResetSliders));
            section.Add(buttonRow);

            return section;
        }

        private Foldout BuildBodySection()
        {
            Foldout section = CreateSection("Body");
            foreach (BodyProportion proportion in ProportionRanges.BodyProportions)
            {
                ProportionRange range = ProportionRanges.Get(proportion);
                Slider slider = CreateSlider(range.displayName, range.minValue, range.maxValue, range.defaultValue);
                BodyProportion capturedProportion = proportion;
                slider.RegisterValueChangedCallback(changeEvent =>
                {
                    if (activeProfile == null) return;
                    activeProfile.bodyProportions.SetValue(capturedProportion, changeEvent.newValue);
                    RaiseChanged(ProfileChangeScope.Body);
                });
                bodySliders[proportion] = slider;
                section.Add(slider);
            }
            return section;
        }

        private Foldout BuildFaceSection()
        {
            Foldout section = CreateSection("Face");
            foreach (FaceProportion proportion in ProportionRanges.FaceProportions)
            {
                ProportionRange range = ProportionRanges.Get(proportion);
                Slider slider = CreateSlider(range.displayName, range.minValue, range.maxValue, range.defaultValue);
                FaceProportion capturedProportion = proportion;
                slider.RegisterValueChangedCallback(changeEvent =>
                {
                    if (activeProfile == null) return;
                    activeProfile.faceProportions.SetValue(capturedProportion, changeEvent.newValue);
                    RaiseChanged(ProfileChangeScope.Face);
                });
                faceSliders[proportion] = slider;
                section.Add(slider);
            }

            var hintLabel = new Label("Eye, face and jaw sliders use bones. Nose and mouth need a blendshape map for your model.");
            hintLabel.style.whiteSpace = WhiteSpace.Normal;
            hintLabel.style.fontSize = 11;
            hintLabel.style.color = new Color(0.7f, 0.72f, 0.78f);
            hintLabel.style.marginTop = 4;
            section.Add(hintLabel);
            return section;
        }

        private Foldout BuildWardrobeSection()
        {
            Foldout section = CreateSection("Hair & Outfit");
            var slotItems = new List<EquipmentItemSO>();

            foreach (EquipmentSlot slot in EditableSlots)
            {
                var choices = new List<string> { NoneChoice };
                var itemIds = new List<string> { null };
                if (catalog != null)
                {
                    catalog.GetItemsForSlot(slot, slotItems);
                    foreach (EquipmentItemSO item in slotItems)
                    {
                        choices.Add(item.DisplayName);
                        itemIds.Add(item.ItemId);
                    }
                }
                if (choices.Count == 1) continue; // Nothing to choose for this slot.

                var dropdown = new DropdownField(slot.ToString(), choices, 0);
                EquipmentSlot capturedSlot = slot;
                dropdown.RegisterValueChangedCallback(_ =>
                {
                    if (activeProfile == null || catalog == null) return;
                    int choiceIndex = dropdown.index;
                    string itemId = choiceIndex >= 0 && choiceIndex < itemIds.Count ? itemIds[choiceIndex] : null;
                    catalog.SetEquippedItem(activeProfile, capturedSlot, itemId);
                    RaiseChanged(ProfileChangeScope.Equipment);
                });

                slotDropdowns[slot] = dropdown;
                slotItemIds[slot] = itemIds;
                section.Add(dropdown);
            }
            return section;
        }

        private Foldout BuildColorSection()
        {
            Foldout section = CreateSection("Colours");
            if (catalog == null) return section;

            foreach (ColorSlotDefinitionSO colorSlot in catalog.ColorSlots)
            {
                if (colorSlot == null) continue;
                var controls = new ColorSlotControls { definition = colorSlot };

                var headerRow = CreateRow();
                headerRow.style.alignItems = Align.Center;
                headerRow.style.marginTop = 6;

                controls.previewSwatch = new VisualElement();
                controls.previewSwatch.style.width = 18;
                controls.previewSwatch.style.height = 18;
                controls.previewSwatch.style.marginRight = 6;
                SetRadius(controls.previewSwatch.style, 4f);
                headerRow.Add(controls.previewSwatch);

                var slotLabel = new Label(colorSlot.DisplayName);
                slotLabel.style.flexGrow = 1;
                slotLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                headerRow.Add(slotLabel);

                ColorSlotControls capturedControls = controls;
                headerRow.Add(CreateButton("Model colour", () => ClearSlotColor(capturedControls)));
                section.Add(headerRow);

                if (colorSlot.SwatchColors.Count > 0)
                {
                    var swatchRow = CreateRow();
                    swatchRow.style.flexWrap = Wrap.Wrap;
                    foreach (Color swatchColor in colorSlot.SwatchColors)
                    {
                        Color capturedColor = swatchColor;
                        var swatchButton = new Button(() => SetSlotColor(capturedControls, capturedColor, true));
                        swatchButton.text = "";
                        swatchButton.style.width = 22;
                        swatchButton.style.height = 22;
                        SetPadding(swatchButton.style, 0f);
                        swatchButton.style.backgroundColor = swatchColor;
                        swatchRow.Add(swatchButton);
                    }
                    section.Add(swatchRow);
                }

                controls.hueSlider = CreateSlider("Hue", 0f, 1f, 0f);
                controls.saturationSlider = CreateSlider("Saturation", 0f, 1f, 0f);
                controls.valueSlider = CreateSlider("Brightness", 0f, 1f, 1f);
                controls.hueSlider.RegisterValueChangedCallback(_ => SetSlotColorFromSliders(capturedControls));
                controls.saturationSlider.RegisterValueChangedCallback(_ => SetSlotColorFromSliders(capturedControls));
                controls.valueSlider.RegisterValueChangedCallback(_ => SetSlotColorFromSliders(capturedControls));
                section.Add(controls.hueSlider);
                section.Add(controls.saturationSlider);
                section.Add(controls.valueSlider);

                colorSlotControls.Add(controls);
            }
            return section;
        }

        // -------------------------------------------------------------- actions

        private void LoadSelectedPreset()
        {
            if (presetDropdown == null || catalog == null || profileLoadChannel == null) return;
            int presetIndex = presetDropdown.index;
            int validIndex = -1;
            foreach (CharacterPresetSO preset in catalog.Presets)
            {
                if (preset == null) continue;
                validIndex++;
                if (validIndex == presetIndex)
                {
                    profileLoadChannel.Raise(preset.CreateProfileCopy());
                    return;
                }
            }
        }

        private void RandomizeProfile()
        {
            if (activeProfile == null || profileLoadChannel == null) return;
            CharacterProfileData randomProfile = activeProfile.Clone();
            CharacterProfileRandomizer.Randomize(randomProfile, catalog, profileRandom);
            profileLoadChannel.Raise(randomProfile);
        }

        private void ResetSliders()
        {
            if (activeProfile == null) return;
            activeProfile.bodyProportions = new BodyProportionData();
            activeProfile.faceProportions = new FaceProportionData();
            RefreshFromProfile();
            RaiseChanged(ProfileChangeScope.Body | ProfileChangeScope.Face);
        }

        private void SetSlotColorFromSliders(ColorSlotControls controls)
        {
            Color mainColor = Color.HSVToRGB(controls.hueSlider.value, controls.saturationSlider.value, controls.valueSlider.value);
            SetSlotColor(controls, mainColor, false);
        }

        private void SetSlotColor(ColorSlotControls controls, Color mainColor, bool updateSliders)
        {
            if (activeProfile == null) return;

            Color shadowColor = ColorSlotDefinitionSO.DeriveShadowColor(mainColor);
            MaterialColorEntry colorEntry = activeProfile.GetOrAddMaterialColor(controls.definition.SlotKey, mainColor, shadowColor);
            colorEntry.mainColor = mainColor;
            colorEntry.shadowColor = shadowColor;

            if (updateSliders) ShowColor(controls, mainColor);
            controls.previewSwatch.style.backgroundColor = mainColor;
            RaiseChanged(ProfileChangeScope.Colors);
        }

        private void ClearSlotColor(ColorSlotControls controls)
        {
            if (activeProfile == null) return;
            activeProfile.RemoveMaterialColor(controls.definition.SlotKey);
            ShowColor(controls, controls.definition.DefaultMainColor);
            controls.previewSwatch.style.backgroundColor = controls.definition.DefaultMainColor;
            RaiseChanged(ProfileChangeScope.Colors);
        }

        private void RaiseChanged(ProfileChangeScope scope)
        {
            if (profileChangedChannel != null) profileChangedChannel.Raise(scope);
        }

        // -------------------------------------------------------------- refresh

        private void RefreshFromProfile()
        {
            if (activeProfile == null) return;

            nameField.SetValueWithoutNotify(activeProfile.characterName);

            foreach (KeyValuePair<BodyProportion, Slider> bodySlider in bodySliders)
            {
                bodySlider.Value.SetValueWithoutNotify(activeProfile.bodyProportions.GetValue(bodySlider.Key));
            }
            foreach (KeyValuePair<FaceProportion, Slider> faceSlider in faceSliders)
            {
                faceSlider.Value.SetValueWithoutNotify(activeProfile.faceProportions.GetValue(faceSlider.Key));
            }

            foreach (KeyValuePair<EquipmentSlot, DropdownField> slotDropdown in slotDropdowns)
            {
                string equippedId = catalog != null ? catalog.GetEquippedItemId(activeProfile, slotDropdown.Key) : null;
                List<string> itemIds = slotItemIds[slotDropdown.Key];
                int choiceIndex = Mathf.Max(0, itemIds.IndexOf(equippedId));
                slotDropdown.Value.SetValueWithoutNotify(slotDropdown.Value.choices[choiceIndex]);
            }

            foreach (ColorSlotControls controls in colorSlotControls)
            {
                MaterialColorEntry colorEntry = activeProfile.FindMaterialColor(controls.definition.SlotKey);
                Color shownColor = colorEntry != null ? colorEntry.mainColor : controls.definition.DefaultMainColor;
                ShowColor(controls, shownColor);
                controls.previewSwatch.style.backgroundColor = shownColor;
            }
        }

        private static void ShowColor(ColorSlotControls controls, Color color)
        {
            Color.RGBToHSV(color, out float hue, out float saturation, out float value);
            controls.hueSlider.SetValueWithoutNotify(hue);
            controls.saturationSlider.SetValueWithoutNotify(saturation);
            controls.valueSlider.SetValueWithoutNotify(value);
        }

        // -------------------------------------------------------------- helpers

        private static Foldout CreateSection(string title)
        {
            var section = new Foldout { text = title, value = true };
            section.style.marginBottom = 6;
            return section;
        }

        private static Slider CreateSlider(string label, float minValue, float maxValue, float initialValue)
        {
            var slider = new Slider(label, minValue, maxValue) { showInputField = true };
            slider.SetValueWithoutNotify(initialValue);
            slider.labelElement.style.minWidth = 100;
            return slider;
        }

        private static VisualElement CreateRow()
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.marginTop = 2;
            row.style.marginBottom = 2;
            return row;
        }

        private static Button CreateButton(string text, System.Action onClicked)
        {
            var button = new Button(onClicked) { text = text };
            button.style.flexGrow = 1;
            return button;
        }

        private static void SetRadius(IStyle style, float radius)
        {
            style.borderTopLeftRadius = radius;
            style.borderTopRightRadius = radius;
            style.borderBottomLeftRadius = radius;
            style.borderBottomRightRadius = radius;
        }

        private static void SetPadding(IStyle style, float padding)
        {
            style.paddingLeft = padding;
            style.paddingRight = padding;
            style.paddingTop = padding;
            style.paddingBottom = padding;
        }
    }
}
