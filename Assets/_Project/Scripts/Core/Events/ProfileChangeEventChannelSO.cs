using UnityEngine;

namespace AnimeStudio.Core.Events
{
    /// <summary>
    /// Raised by the creator UI after it edits the active profile in place.
    /// The customizer listens and re-applies only the touched scope.
    /// </summary>
    [CreateAssetMenu(menuName = "AnimeStudio/Events/Profile Change Event Channel", fileName = "ProfileChangeEventChannel")]
    public sealed class ProfileChangeEventChannelSO : EventChannelSO<ProfileChangeScope>
    {
    }
}
