using System.Collections.Generic;
using UnityEngine;

namespace AnimeStudio.Data
{
    /// <summary>Generates a random but plausible profile inside the slider ranges.</summary>
    public static class CharacterProfileRandomizer
    {
        private static readonly EquipmentSlot[] RandomizedSlots = { EquipmentSlot.Hair, EquipmentSlot.Outfit };

        public static void Randomize(CharacterProfileData profile, CustomizationCatalogSO catalog, System.Random random)
        {
            profile.EnsureInitialized();

            foreach (BodyProportion proportion in ProportionRanges.BodyProportions)
            {
                ProportionRange range = ProportionRanges.Get(proportion);
                profile.bodyProportions.SetValue(proportion, SampleAroundDefault(range, random));
            }
            foreach (FaceProportion proportion in ProportionRanges.FaceProportions)
            {
                ProportionRange range = ProportionRanges.Get(proportion);
                profile.faceProportions.SetValue(proportion, SampleAroundDefault(range, random));
            }

            if (catalog == null) return;

            var slotItems = new List<EquipmentItemSO>();
            foreach (EquipmentSlot slot in RandomizedSlots)
            {
                catalog.GetItemsForSlot(slot, slotItems);
                if (slotItems.Count > 0)
                {
                    catalog.SetEquippedItem(profile, slot, slotItems[random.Next(slotItems.Count)].ItemId);
                }
            }

            foreach (ColorSlotDefinitionSO colorSlot in catalog.ColorSlots)
            {
                if (colorSlot == null || colorSlot.SwatchColors.Count == 0) continue;
                Color mainColor = colorSlot.SwatchColors[random.Next(colorSlot.SwatchColors.Count)];
                MaterialColorEntry colorEntry = profile.GetOrAddMaterialColor(
                    colorSlot.SlotKey, mainColor, ColorSlotDefinitionSO.DeriveShadowColor(mainColor));
                colorEntry.mainColor = mainColor;
                colorEntry.shadowColor = ColorSlotDefinitionSO.DeriveShadowColor(mainColor);
            }

            ProportionRanges.ClampProfile(profile);
        }

        // Average of two uniform samples: values cluster near the default, extremes stay rare.
        private static float SampleAroundDefault(ProportionRange range, System.Random random)
        {
            float blend = (float)((random.NextDouble() + random.NextDouble()) * 0.5);
            float lowerSpan = range.defaultValue - range.minValue;
            float upperSpan = range.maxValue - range.defaultValue;
            float offset = (blend - 0.5f) * 2f;
            return offset < 0f ? range.defaultValue + offset * lowerSpan : range.defaultValue + offset * upperSpan;
        }
    }
}
