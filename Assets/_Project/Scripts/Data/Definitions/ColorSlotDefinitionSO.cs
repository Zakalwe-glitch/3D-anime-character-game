using System.Collections.Generic;
using UnityEngine;

namespace AnimeStudio.Data
{
    /// <summary>
    /// A recolourable part of the character (skin, hair, eyes, outfit...).
    /// Base-model renderers join a slot when one of their material names
    /// contains a keyword; equipment joins through EquipmentItemSO.ColorSlotKey.
    /// </summary>
    [CreateAssetMenu(menuName = "AnimeStudio/Customization/Color Slot", fileName = "ColorSlot")]
    public sealed class ColorSlotDefinitionSO : ScriptableObject
    {
        [SerializeField] private string slotKey = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private Color defaultMainColor = Color.white;
        [SerializeField] private Color defaultShadowColor = new Color(0.8f, 0.75f, 0.8f, 1f);
        [Tooltip("Case-insensitive substrings matched against base-model material names.")]
        [SerializeField] private List<string> materialNameKeywords = new List<string>();
        [SerializeField] private List<Color> swatchColors = new List<Color>();

        public string SlotKey => slotKey;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public Color DefaultMainColor => defaultMainColor;
        public Color DefaultShadowColor => defaultShadowColor;
        public IReadOnlyList<string> MaterialNameKeywords => materialNameKeywords;
        public IReadOnlyList<Color> SwatchColors => swatchColors;

        public void Configure(string newSlotKey, string newDisplayName, Color newDefaultMainColor,
            List<string> newKeywords, List<Color> newSwatches)
        {
            slotKey = newSlotKey;
            displayName = newDisplayName;
            defaultMainColor = newDefaultMainColor;
            defaultShadowColor = DeriveShadowColor(newDefaultMainColor);
            materialNameKeywords = newKeywords ?? new List<string>();
            swatchColors = newSwatches ?? new List<Color>();
        }

        public bool MatchesMaterialName(string materialName)
        {
            if (string.IsNullOrEmpty(materialName)) return false;
            for (int keywordIndex = 0; keywordIndex < materialNameKeywords.Count; keywordIndex++)
            {
                string keyword = materialNameKeywords[keywordIndex];
                if (!string.IsNullOrEmpty(keyword) &&
                    materialName.IndexOf(keyword, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Anime-style shade: darker, slightly more saturated, hue nudged toward cool.</summary>
        public static Color DeriveShadowColor(Color mainColor)
        {
            Color.RGBToHSV(mainColor, out float hue, out float saturation, out float value);
            float shadeHue = Mathf.Repeat(hue + 0.02f, 1f);
            Color shadowColor = Color.HSVToRGB(shadeHue, Mathf.Clamp01(saturation * 1.15f + 0.05f), value * 0.78f);
            shadowColor.a = mainColor.a;
            return shadowColor;
        }
    }
}
