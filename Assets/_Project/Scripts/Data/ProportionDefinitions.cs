namespace AnimeStudio.Data
{
    /// <summary>Body sliders stored in <see cref="BodyProportionData"/>.</summary>
    public enum BodyProportion
    {
        HeightScale,
        HeadScale,
        NeckLength,
        ShoulderWidth,
        ChestScale,
        WaistWidth,
        HipWidth,
        ArmLength,
        LegLength
    }

    /// <summary>Face sliders stored in <see cref="FaceProportionData"/>.</summary>
    public enum FaceProportion
    {
        FaceWidth,
        JawWidth,
        EyeSize,
        EyeSpacing,
        EyeHeight,
        NoseScale,
        MouthWidth
    }

    /// <summary>Display label and allowed range for one slider.</summary>
    public readonly struct ProportionRange
    {
        public readonly string displayName;
        public readonly float minValue;
        public readonly float maxValue;
        public readonly float defaultValue;

        public ProportionRange(string displayName, float minValue, float maxValue, float defaultValue)
        {
            this.displayName = displayName;
            this.minValue = minValue;
            this.maxValue = maxValue;
            this.defaultValue = defaultValue;
        }
    }

    /// <summary>
    /// Single table of slider labels and limits, shared by the creator UI, the
    /// randomizer and profile validation (step 3 clamps loaded cards to these).
    /// </summary>
    public static class ProportionRanges
    {
        public static readonly BodyProportion[] BodyProportions =
        {
            BodyProportion.HeightScale, BodyProportion.HeadScale, BodyProportion.NeckLength,
            BodyProportion.ShoulderWidth, BodyProportion.ChestScale, BodyProportion.WaistWidth,
            BodyProportion.HipWidth, BodyProportion.ArmLength, BodyProportion.LegLength
        };

        public static readonly FaceProportion[] FaceProportions =
        {
            FaceProportion.FaceWidth, FaceProportion.JawWidth, FaceProportion.EyeSize,
            FaceProportion.EyeSpacing, FaceProportion.EyeHeight, FaceProportion.NoseScale,
            FaceProportion.MouthWidth
        };

        public static ProportionRange Get(BodyProportion proportion)
        {
            switch (proportion)
            {
                case BodyProportion.HeightScale: return new ProportionRange("Height", 0.85f, 1.15f, 1f);
                case BodyProportion.HeadScale: return new ProportionRange("Head size", 0.85f, 1.2f, 1f);
                case BodyProportion.NeckLength: return new ProportionRange("Neck length", 0.6f, 1.5f, 1f);
                case BodyProportion.ShoulderWidth: return new ProportionRange("Shoulder width", 0.8f, 1.25f, 1f);
                case BodyProportion.ChestScale: return new ProportionRange("Chest", 0.85f, 1.2f, 1f);
                case BodyProportion.WaistWidth: return new ProportionRange("Waist width", 0.8f, 1.2f, 1f);
                case BodyProportion.HipWidth: return new ProportionRange("Hip width", 0.85f, 1.2f, 1f);
                case BodyProportion.ArmLength: return new ProportionRange("Arm length", 0.85f, 1.15f, 1f);
                case BodyProportion.LegLength: return new ProportionRange("Leg length", 0.85f, 1.2f, 1f);
                default: return new ProportionRange(proportion.ToString(), 0.5f, 1.5f, 1f);
            }
        }

        public static ProportionRange Get(FaceProportion proportion)
        {
            switch (proportion)
            {
                case FaceProportion.FaceWidth: return new ProportionRange("Face width", 0f, 1f, 0.5f);
                case FaceProportion.JawWidth: return new ProportionRange("Jaw width", 0f, 1f, 0.5f);
                case FaceProportion.EyeSize: return new ProportionRange("Eye size", 0f, 1f, 0.5f);
                case FaceProportion.EyeSpacing: return new ProportionRange("Eye spacing", 0f, 1f, 0.5f);
                case FaceProportion.EyeHeight: return new ProportionRange("Eye height", 0f, 1f, 0.5f);
                case FaceProportion.NoseScale: return new ProportionRange("Nose size", 0f, 1f, 0.5f);
                case FaceProportion.MouthWidth: return new ProportionRange("Mouth width", 0f, 1f, 0.5f);
                default: return new ProportionRange(proportion.ToString(), 0f, 1f, 0.5f);
            }
        }

        /// <summary>Clamps every slider into its allowed range (used on load and after randomizing).</summary>
        public static void ClampProfile(CharacterProfileData profile)
        {
            foreach (BodyProportion proportion in BodyProportions)
            {
                ProportionRange range = Get(proportion);
                float value = profile.bodyProportions.GetValue(proportion);
                profile.bodyProportions.SetValue(proportion, ClampOrDefault(value, range));
            }
            foreach (FaceProportion proportion in FaceProportions)
            {
                ProportionRange range = Get(proportion);
                float value = profile.faceProportions.GetValue(proportion);
                profile.faceProportions.SetValue(proportion, ClampOrDefault(value, range));
            }
        }

        private static float ClampOrDefault(float value, ProportionRange range)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return range.defaultValue;
            return value < range.minValue ? range.minValue : value > range.maxValue ? range.maxValue : value;
        }
    }
}
