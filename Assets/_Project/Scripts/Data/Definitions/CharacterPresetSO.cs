using UnityEngine;

namespace AnimeStudio.Data
{
    /// <summary>A ready-made starting character shown in the creator's preset list.</summary>
    [CreateAssetMenu(menuName = "AnimeStudio/Customization/Character Preset", fileName = "CharacterPreset")]
    public sealed class CharacterPresetSO : ScriptableObject
    {
        [SerializeField] private string presetId = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private CharacterProfileData profile = new CharacterProfileData();

        public string PresetId => presetId;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;

        /// <summary>Returns a copy so callers can edit it without touching the asset.</summary>
        public CharacterProfileData CreateProfileCopy()
        {
            CharacterProfileData profileCopy = profile != null ? profile.Clone() : new CharacterProfileData();
            profileCopy.EnsureInitialized();
            return profileCopy;
        }

        public void Configure(string newPresetId, string newDisplayName, CharacterProfileData newProfile)
        {
            presetId = newPresetId;
            displayName = newDisplayName;
            profile = newProfile != null ? newProfile.Clone() : new CharacterProfileData();
        }
    }
}
