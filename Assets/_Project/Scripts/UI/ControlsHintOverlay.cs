using UnityEngine;

namespace AnimeStudio.UI
{
    /// <summary>
    /// Temporary on-screen controls hint for the test stage. Replaced by the
    /// real UI in step 2. Uses IMGUI with cached content to avoid per-frame allocations.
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
            if (keyboard != null && keyboard.hKey.wasPressedThisFrame) overlayVisible = !overlayVisible;
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.H)) overlayVisible = !overlayVisible;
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
            GUI.Box(new Rect(12f, Screen.height - hintSize.y - 12f, hintSize.x, hintSize.y), HintContent, hintStyle);
        }
    }
}
