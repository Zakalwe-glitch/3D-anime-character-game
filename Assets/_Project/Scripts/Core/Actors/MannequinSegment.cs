using UnityEngine;

namespace AnimeStudio.Core.Actors
{
    /// <summary>
    /// Capsule limb of the procedural mannequin, spanning from its parent bone to
    /// a child bone. Refits when the actor's proportions change, so length sliders
    /// stretch the limb instead of leaving a gap. Skinned models don't need this.
    /// </summary>
    public sealed class MannequinSegment : MonoBehaviour
    {
        [SerializeField] private Transform endBone;
        [SerializeField] private float segmentRadius = 0.05f;

        private ActorRig ownerRig;

        public void Configure(Transform segmentEndBone, float radius)
        {
            endBone = segmentEndBone;
            segmentRadius = radius;
            Refit();
        }

        // Start, not OnEnable: the builder adds ActorRig after the segments exist.
        private void Start()
        {
            ownerRig = GetComponentInParent<ActorRig>();
            if (ownerRig != null) ownerRig.ProportionsChanged += Refit;
            Refit();
        }

        private void OnDestroy()
        {
            if (ownerRig != null) ownerRig.ProportionsChanged -= Refit;
        }

        /// <summary>Places and sizes the capsule between the start bone (parent) and the end bone.</summary>
        public void Refit()
        {
            if (endBone == null) return;

            Vector3 localEnd = endBone.localPosition;
            float segmentLength = localEnd.magnitude;
            if (segmentLength < 1e-5f) return;

            transform.localPosition = localEnd * 0.5f;
            transform.localRotation = Quaternion.FromToRotation(Vector3.up, localEnd / segmentLength);
            // Unity capsule: height 2, radius 0.5 along Y.
            transform.localScale = new Vector3(segmentRadius * 2f, segmentLength * 0.5f, segmentRadius * 2f);
        }
    }
}
