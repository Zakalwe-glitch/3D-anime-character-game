namespace AnimeStudio.Core
{
    /// <summary>
    /// Shared flags that let UI tell world-space controls (orbit camera, studio
    /// gizmos) that the pointer or keyboard belongs to the interface right now.
    /// UI writes, scene controls read; neither references the other.
    /// </summary>
    public static class InterfaceInputState
    {
        /// <summary>Pointer is over an interface panel: drags and scrolls should not move the camera.</summary>
        public static bool PointerOverInterface { get; set; }

        /// <summary>A text field has focus: keyboard shortcuts should be ignored.</summary>
        public static bool KeyboardCapturedByInterface { get; set; }

        public static void Reset()
        {
            PointerOverInterface = false;
            KeyboardCapturedByInterface = false;
        }
    }
}
