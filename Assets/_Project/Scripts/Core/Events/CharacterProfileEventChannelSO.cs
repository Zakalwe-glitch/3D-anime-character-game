using AnimeStudio.Data;
using UnityEngine;

namespace AnimeStudio.Core.Events
{
    /// <summary>
    /// Carries a CharacterProfileData. Used as "active profile changed" (customizer to UI)
    /// and as "load this profile" requests (UI, presets and later card loading to customizer).
    /// </summary>
    [CreateAssetMenu(menuName = "AnimeStudio/Events/Character Profile Event Channel", fileName = "CharacterProfileEventChannel")]
    public sealed class CharacterProfileEventChannelSO : EventChannelSO<CharacterProfileData>
    {
    }
}
