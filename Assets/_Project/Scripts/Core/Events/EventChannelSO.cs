using System;
using UnityEngine;

namespace AnimeStudio.Core.Events
{
    /// <summary>
    /// Base class for ScriptableObject event channels. UI and gameplay systems
    /// communicate through these assets instead of referencing each other directly.
    /// Create concrete subclasses (one per payload type) so Unity can serialize them.
    /// </summary>
    public abstract class EventChannelSO<TPayload> : ScriptableObject
    {
        public event Action<TPayload> OnRaised;

        public void Raise(TPayload payload)
        {
            OnRaised?.Invoke(payload);
        }
    }
}
