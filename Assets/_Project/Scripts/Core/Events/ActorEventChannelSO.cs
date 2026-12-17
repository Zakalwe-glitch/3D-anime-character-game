using AnimeStudio.Core.Actors;
using UnityEngine;

namespace AnimeStudio.Core.Events
{
    /// <summary>Broadcasts actor lifecycle events (spawned, selected, removed).</summary>
    [CreateAssetMenu(menuName = "AnimeStudio/Events/Actor Event Channel", fileName = "ActorEventChannel")]
    public sealed class ActorEventChannelSO : EventChannelSO<ActorRig>
    {
    }
}
