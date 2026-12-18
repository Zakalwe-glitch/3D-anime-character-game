using System;
using System.Collections.Generic;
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

        /// <summary>Names of the models this provider can load by name. Empty if it only has a default.</summary>
        public virtual IReadOnlyList<string> AvailableModels => Array.Empty<string>();

        /// <summary>Name of the model the parameterless LoadModel picks, or null.</summary>
        public virtual string DefaultModelName => null;

        /// <summary>Load a specific model from <see cref="AvailableModels"/>. Same callback contract as LoadModel.</summary>
        public virtual void LoadModel(string modelName, Action<GameObject> onCompleted)
        {
            LoadModel(onCompleted);
        }
    }
}
