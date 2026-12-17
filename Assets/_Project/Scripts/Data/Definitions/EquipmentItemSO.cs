using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimeStudio.Data
{
    /// <summary>Wardrobe slots. One item per slot is equipped at a time.</summary>
    public enum EquipmentSlot
    {
        Hair,
        Outfit,
        Headwear,
        Accessory
    }

    /// <summary>How an equipment part is attached to the actor.</summary>
    public enum EquipmentAttachMode
    {
        /// <summary>Rigid part parented to one humanoid bone (hair cap, hat, glasses).</summary>
        AttachToBone,
        /// <summary>Skinned mesh authored on the same skeleton; its bones are rebound to the actor's bones by name.</summary>
        SkinToActorSkeleton
    }

    /// <summary>Built-in primitive used when a part has no prefab (starter placeholder content).</summary>
    public enum PlaceholderShape
    {
        None,
        Sphere,
        Capsule,
        Cube,
        Cylinder
    }

    [Serializable]
    public sealed class EquipmentPart
    {
        public GameObject partPrefab;
        public PlaceholderShape placeholderShape = PlaceholderShape.None;
        public EquipmentAttachMode attachMode = EquipmentAttachMode.AttachToBone;
        public HumanBodyBones attachBone = HumanBodyBones.Head;

        [Tooltip("Offset from the bone in actor-aligned axes (X right, Y up, Z forward), metres.")]
        public Vector3 localPosition = Vector3.zero;
        [Tooltip("Rotation in actor-aligned axes, degrees.")]
        public Vector3 localEulerAngles = Vector3.zero;
        public Vector3 localScale = Vector3.one;
    }

    /// <summary>
    /// One wearable item: hair style, outfit, hat or accessory. Items are
    /// referenced from profiles by <see cref="itemId"/>, never by asset path.
    /// </summary>
    [CreateAssetMenu(menuName = "AnimeStudio/Customization/Equipment Item", fileName = "EquipmentItem")]
    public sealed class EquipmentItemSO : ScriptableObject
    {
        [SerializeField] private string itemId = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private EquipmentSlot slot = EquipmentSlot.Hair;
        [Tooltip("Colour slot (ColorSlotDefinitionSO.SlotKey) that tints this item's renderers.")]
        [SerializeField] private string colorSlotKey = "";
        [SerializeField] private Color defaultColor = Color.white;
        [SerializeField] private Texture2D thumbnail;
        [SerializeField] private List<EquipmentPart> parts = new List<EquipmentPart>();

        public string ItemId => itemId;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public EquipmentSlot Slot => slot;
        public string ColorSlotKey => colorSlotKey;
        public Color DefaultColor => defaultColor;
        public Texture2D Thumbnail => thumbnail;
        public IReadOnlyList<EquipmentPart> Parts => parts;

        /// <summary>Editor/builder setup. Runtime code treats items as read-only.</summary>
        public void Configure(string newItemId, string newDisplayName, EquipmentSlot newSlot,
            string newColorSlotKey, Color newDefaultColor, List<EquipmentPart> newParts)
        {
            itemId = newItemId;
            displayName = newDisplayName;
            slot = newSlot;
            colorSlotKey = newColorSlotKey;
            defaultColor = newDefaultColor;
            parts = newParts ?? new List<EquipmentPart>();
        }
    }
}
