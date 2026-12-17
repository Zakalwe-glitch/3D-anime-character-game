using UnityEngine;

namespace AnimeStudio.UI
{
    /// <summary>
    /// Temporary on-screen controls hint for the test stage. Kept alongside the
    /// creator panel until a proper help screen exists. Uses IMGUI with cached content to avoid per-frame allocations.
    /// </summary>
    public sealed class ControlsHintOverlay : MonoBehaviour
    {
        [SerializeField] private bool overlayVisible = true;

        private const string HintText =
            "Orbit: drag    Pan: Option/Shift + drag or middle-drag    Zoom: scroll / two-finger swipe\n" +
            "F: frame actor    R: reset view    H: hide this hint";

        private static readonly GUIContent HintContent = new GUIContent(HintText);
        private GUIStyle hintStyle;

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.hKey.wasPressedThisFrame && !AnimeStudio.Core.InterfaceInputState.KeyboardCapturedByInterface)
            {
                overlayVisible = !overlayVisible;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.H) && !AnimeStudio.Core.InterfaceInputState.KeyboardCapturedByInterface)
            {
                overlayVisible = !overlayVisible;
            }
#endif
        }

        private void OnGUI()
        {
            if (!overlayVisible) return;

            if (hintStyle == null)
            {
                hintStyle = new GUIStyle(GUI.skin.box)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontSize = 13,
                    padding = new RectOffset(10, 10, 6, 6)
                };
            }

            Vector2 hintSize = hintStyle.CalcSize(HintContent);
            // Bottom-right, clear of the creator panel on the left.
            GUI.Box(new Rect(Screen.width - hintSize.x - 12f, Screen.height - hintSize.y - 12f, hintSize.x, hintSize.y), HintContent, hintStyle);
        }
    }
}
