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
