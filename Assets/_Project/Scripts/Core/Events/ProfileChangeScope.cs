using System;

namespace AnimeStudio.Core.Events
{
    /// <summary>Which part of the active CharacterProfileData an edit touched.</summary>
    [Flags]
    public enum ProfileChangeScope
    {
        None = 0,
        Body = 1 << 0,
        Face = 1 << 1,
        Colors = 1 << 2,
        Equipment = 1 << 3,
        Identity = 1 << 4,
        All = Body | Face | Colors | Equipment | Identity
    }
}
