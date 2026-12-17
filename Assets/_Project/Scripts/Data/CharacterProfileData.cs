using System;
using System.Collections.Generic;
using UnityEngine;

namespace AnimeStudio.Data
{
    /// <summary>
    /// Complete, serializable state of one customized character. This is the
    /// single source of truth that the character creator edits, that PNG cards
    /// embed, and that studio scenes reference. Plain C# (no UnityEngine.Object
    /// references) so it round-trips through JsonUtility.
    /// </summary>
    [Serializable]
    public sealed class CharacterProfileData
    {
        public const int CurrentFormatVersion = 1;

        public int formatVersion = CurrentFormatVersion;
        public string characterName = "New Character";
        public string author = "";
        public string baseModelId = "";

        public BodyProportionData bodyProportions = new BodyProportionData();
        public FaceProportionData faceProportions = new FaceProportionData();

        public List<BlendshapeEntry> blendshapes = new List<BlendshapeEntry>();
        public List<BoneOverrideEntry> boneOverrides = new List<BoneOverrideEntry>();
        public List<MaterialColorEntry> materialColors = new List<MaterialColorEntry>();
        public List<string> equippedItemIds = new List<string>();

        /// <summary>Deep copy through the same JSON path that cards use.</summary>
        public CharacterProfileData Clone()
        {
            return JsonUtility.FromJson<CharacterProfileData>(JsonUtility.ToJson(this));
        }

        /// <summary>Overwrites every field with a deep copy of <paramref name="source"/>.</summary>
        public void CopyFrom(CharacterProfileData source)
        {
            if (source == null || ReferenceEquals(source, this)) return;
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source), this);
        }

        /// <summary>Fills nulls left by older or hand-made JSON so consumers never null-check.</summary>
        public void EnsureInitialized()
        {
            if (bodyProportions == null) bodyProportions = new BodyProportionData();
            if (faceProportions == null) faceProportions = new FaceProportionData();
            if (blendshapes == null) blendshapes = new List<BlendshapeEntry>();
            if (boneOverrides == null) boneOverrides = new List<BoneOverrideEntry>();
            if (materialColors == null) materialColors = new List<MaterialColorEntry>();
            if (equippedItemIds == null) equippedItemIds = new List<string>();
            if (characterName == null) characterName = "";
            if (author == null) author = "";
            if (baseModelId == null) baseModelId = "";
        }

        public MaterialColorEntry FindMaterialColor(string slotKey)
        {
            for (int entryIndex = 0; entryIndex < materialColors.Count; entryIndex++)
            {
                if (materialColors[entryIndex].slotKey == slotKey) return materialColors[entryIndex];
            }
            return null;
        }

        /// <summary>Returns the colour entry for a slot, adding one with the given defaults if missing.</summary>
        public MaterialColorEntry GetOrAddMaterialColor(string slotKey, Color defaultMainColor, Color defaultShadowColor)
        {
            MaterialColorEntry colorEntry = FindMaterialColor(slotKey);
            if (colorEntry != null) return colorEntry;

            colorEntry = new MaterialColorEntry
            {
                slotKey = slotKey,
                mainColor = defaultMainColor,
                shadowColor = defaultShadowColor
            };
            materialColors.Add(colorEntry);
            return colorEntry;
        }

        public bool RemoveMaterialColor(string slotKey)
        {
            for (int entryIndex = materialColors.Count - 1; entryIndex >= 0; entryIndex--)
            {
                if (materialColors[entryIndex].slotKey == slotKey)
                {
                    materialColors.RemoveAt(entryIndex);
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>Normalized body sliders. 1 = base model default.</summary>
    [Serializable]
    public sealed class BodyProportionData
    {
        public float heightScale = 1f;
        public float headScale = 1f;
        public float neckLength = 1f;
        public float shoulderWidth = 1f;
        public float chestScale = 1f;
        public float waistWidth = 1f;
        public float hipWidth = 1f;
        public float armLength = 1f;
        public float legLength = 1f;

        public float GetValue(BodyProportion proportion)
        {
            switch (proportion)
            {
                case BodyProportion.HeightScale: return heightScale;
                case BodyProportion.HeadScale: return headScale;
                case BodyProportion.NeckLength: return neckLength;
                case BodyProportion.ShoulderWidth: return shoulderWidth;
                case BodyProportion.ChestScale: return chestScale;
                case BodyProportion.WaistWidth: return waistWidth;
                case BodyProportion.HipWidth: return hipWidth;
                case BodyProportion.ArmLength: return armLength;
                case BodyProportion.LegLength: return legLength;
                default: return 1f;
            }
        }

        public void SetValue(BodyProportion proportion, float value)
        {
            switch (proportion)
            {
                case BodyProportion.HeightScale: heightScale = value; break;
                case BodyProportion.HeadScale: headScale = value; break;
                case BodyProportion.NeckLength: neckLength = value; break;
                case BodyProportion.ShoulderWidth: shoulderWidth = value; break;
                case BodyProportion.ChestScale: chestScale = value; break;
                case BodyProportion.WaistWidth: waistWidth = value; break;
                case BodyProportion.HipWidth: hipWidth = value; break;
                case BodyProportion.ArmLength: armLength = value; break;
                case BodyProportion.LegLength: legLength = value; break;
            }
        }
    }

    /// <summary>Normalized face sliders. 0.5 = base model default for blendshape-driven values.</summary>
    [Serializable]
    public sealed class FaceProportionData
    {
        public float faceWidth = 0.5f;
        public float jawWidth = 0.5f;
        public float eyeSize = 0.5f;
        public float eyeSpacing = 0.5f;
        public float eyeHeight = 0.5f;
        public float noseScale = 0.5f;
        public float mouthWidth = 0.5f;

        public float GetValue(FaceProportion proportion)
        {
            switch (proportion)
            {
                case FaceProportion.FaceWidth: return faceWidth;
                case FaceProportion.JawWidth: return jawWidth;
                case FaceProportion.EyeSize: return eyeSize;
                case FaceProportion.EyeSpacing: return eyeSpacing;
                case FaceProportion.EyeHeight: return eyeHeight;
                case FaceProportion.NoseScale: return noseScale;
                case FaceProportion.MouthWidth: return mouthWidth;
                default: return 0.5f;
            }
        }

        public void SetValue(FaceProportion proportion, float value)
        {
            switch (proportion)
            {
                case FaceProportion.FaceWidth: faceWidth = value; break;
                case FaceProportion.JawWidth: jawWidth = value; break;
                case FaceProportion.EyeSize: eyeSize = value; break;
                case FaceProportion.EyeSpacing: eyeSpacing = value; break;
                case FaceProportion.EyeHeight: eyeHeight = value; break;
                case FaceProportion.NoseScale: noseScale = value; break;
                case FaceProportion.MouthWidth: mouthWidth = value; break;
            }
        }
    }

    [Serializable]
    public sealed class BlendshapeEntry
    {
        public string key;
        public float weight;
    }

    [Serializable]
    public sealed class BoneOverrideEntry
    {
        public string boneName;
        public Vector3 scale = Vector3.one;
        public Vector3 positionOffset = Vector3.zero;
    }

    [Serializable]
    public sealed class MaterialColorEntry
    {
        public string slotKey;
        public Color mainColor = Color.white;
        public Color shadowColor = new Color(0.8f, 0.75f, 0.8f, 1f);
        public Color rimColor = Color.black;
    }
}
