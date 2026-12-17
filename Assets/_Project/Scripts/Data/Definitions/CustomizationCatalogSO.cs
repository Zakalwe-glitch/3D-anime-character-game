using System.Collections.Generic;
using UnityEngine;

namespace AnimeStudio.Data
{
    /// <summary>
    /// Everything the character creator can offer: equipment, colour slots,
    /// presets and blendshape maps. Both the customizer and the UI read this
    /// asset, so neither needs to know about the other.
    /// </summary>
    [CreateAssetMenu(menuName = "AnimeStudio/Customization/Customization Catalog", fileName = "CustomizationCatalog")]
    public sealed class CustomizationCatalogSO : ScriptableObject
    {
        [SerializeField] private List<EquipmentItemSO> equipmentItems = new List<EquipmentItemSO>();
        [SerializeField] private List<ColorSlotDefinitionSO> colorSlots = new List<ColorSlotDefinitionSO>();
        [SerializeField] private List<CharacterPresetSO> presets = new List<CharacterPresetSO>();
        [SerializeField] private List<BlendshapeMapSO> blendshapeMaps = new List<BlendshapeMapSO>();

        public IReadOnlyList<EquipmentItemSO> EquipmentItems => equipmentItems;
        public IReadOnlyList<ColorSlotDefinitionSO> ColorSlots => colorSlots;
        public IReadOnlyList<CharacterPresetSO> Presets => presets;
        public IReadOnlyList<BlendshapeMapSO> BlendshapeMaps => blendshapeMaps;

        public void Configure(List<EquipmentItemSO> newItems, List<ColorSlotDefinitionSO> newColorSlots,
            List<CharacterPresetSO> newPresets, List<BlendshapeMapSO> newBlendshapeMaps)
        {
            equipmentItems = newItems ?? new List<EquipmentItemSO>();
            colorSlots = newColorSlots ?? new List<ColorSlotDefinitionSO>();
            presets = newPresets ?? new List<CharacterPresetSO>();
            blendshapeMaps = newBlendshapeMaps ?? new List<BlendshapeMapSO>();
        }

        public EquipmentItemSO FindItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            for (int itemIndex = 0; itemIndex < equipmentItems.Count; itemIndex++)
            {
                EquipmentItemSO item = equipmentItems[itemIndex];
                if (item != null && item.ItemId == itemId) return item;
            }
            return null;
        }

        public ColorSlotDefinitionSO FindColorSlot(string slotKey)
        {
            if (string.IsNullOrEmpty(slotKey)) return null;
            for (int slotIndex = 0; slotIndex < colorSlots.Count; slotIndex++)
            {
                ColorSlotDefinitionSO colorSlot = colorSlots[slotIndex];
                if (colorSlot != null && colorSlot.SlotKey == slotKey) return colorSlot;
            }
            return null;
        }

        /// <summary>Map whose base model id matches, else the first map with an empty id.</summary>
        public BlendshapeMapSO FindBlendshapeMap(string baseModelId)
        {
            BlendshapeMapSO fallbackMap = null;
            for (int mapIndex = 0; mapIndex < blendshapeMaps.Count; mapIndex++)
            {
                BlendshapeMapSO map = blendshapeMaps[mapIndex];
                if (map == null) continue;
                if (!string.IsNullOrEmpty(baseModelId) && map.BaseModelId == baseModelId) return map;
                if (fallbackMap == null && string.IsNullOrEmpty(map.BaseModelId)) fallbackMap = map;
            }
            return fallbackMap;
        }

        public void GetItemsForSlot(EquipmentSlot slot, List<EquipmentItemSO> results)
        {
            results.Clear();
            for (int itemIndex = 0; itemIndex < equipmentItems.Count; itemIndex++)
            {
                EquipmentItemSO item = equipmentItems[itemIndex];
                if (item != null && item.Slot == slot) results.Add(item);
            }
        }

        /// <summary>Id of the item the profile has in this slot, or null.</summary>
        public string GetEquippedItemId(CharacterProfileData profile, EquipmentSlot slot)
        {
            for (int idIndex = 0; idIndex < profile.equippedItemIds.Count; idIndex++)
            {
                EquipmentItemSO item = FindItem(profile.equippedItemIds[idIndex]);
                if (item != null && item.Slot == slot) return item.ItemId;
            }
            return null;
        }

        /// <summary>Puts <paramref name="itemId"/> in its slot, replacing what was there. Null or empty clears the slot.</summary>
        public void SetEquippedItem(CharacterProfileData profile, EquipmentSlot slot, string itemId)
        {
            for (int idIndex = profile.equippedItemIds.Count - 1; idIndex >= 0; idIndex--)
            {
                EquipmentItemSO equippedItem = FindItem(profile.equippedItemIds[idIndex]);
                if (equippedItem != null && equippedItem.Slot == slot)
                {
                    profile.equippedItemIds.RemoveAt(idIndex);
                }
            }

            EquipmentItemSO newItem = FindItem(itemId);
            if (newItem != null && newItem.Slot == slot)
            {
                profile.equippedItemIds.Add(newItem.ItemId);
            }
        }
    }
}
