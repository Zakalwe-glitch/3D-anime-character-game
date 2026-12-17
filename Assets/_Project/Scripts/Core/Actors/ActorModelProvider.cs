using System;
using UnityEngine;

namespace AnimeStudio.Core.Actors
{
    /// <summary>
    /// Supplies a character model for an actor. Implementations live in
    /// optional integration assemblies (for example VRM) so the core assembly
    /// has no hard dependency on third-party packages.
    /// </summary>
    public abstract class ActorModelProvider : MonoBehaviour
    {
        /// <summary>
        /// Begin loading a model. Invoke <paramref name="onCompleted"/> exactly once
        /// with the model root, or with null if nothing could be loaded.
        /// </summary>
        public abstract void LoadModel(Action<GameObject> onCompleted);
    }
}
