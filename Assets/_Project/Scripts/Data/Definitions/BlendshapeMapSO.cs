using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimeStudio.Data
{
    /// <summary>
    /// Maps face sliders to a base model's blendshape names. Each model family
    /// names its shapes differently, so there is one map per base model
    /// (matched on CharacterProfileData.baseModelId, or used as the default).
    /// Slider 0.5 is neutral; below drives <c>decreaseBlendshape</c>, above drives <c>increaseBlendshape</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "AnimeStudio/Customization/Blendshape Map", fileName = "BlendshapeMap")]
    public sealed class BlendshapeMapSO : ScriptableObject
    {
        [Serializable]
        public sealed class FaceBlendshapeBinding
        {
            public FaceProportion faceProportion;
            public string decreaseBlendshape = "";
            public string increaseBlendshape = "";
            [Range(0f, 100f)] public float maxWeight = 100f;
        }

        [Tooltip("Base model id this map applies to. Empty = fallback for any model.")]
        [SerializeField] private string baseModelId = "";
        [SerializeField] private List<FaceBlendshapeBinding> bindings = new List<FaceBlendshapeBinding>();

        public string BaseModelId => baseModelId;
        public IReadOnlyList<FaceBlendshapeBinding> Bindings => bindings;
    }
}
