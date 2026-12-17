using UnityEngine;

namespace AnimeStudio.Core
{
    /// <summary>
    /// Caps frame rate to keep a fanless MacBook Air cool. Drops to a lower
    /// rate while the window is unfocused.
    /// </summary>
    public sealed class MacThermalOptimizer : MonoBehaviour
    {
        [SerializeField, Range(30, 120)] private int focusedFrameRate = 60;
        [SerializeField, Range(5, 60)] private int unfocusedFrameRate = 15;
        [SerializeField] private bool useVSync = true;

        private void Awake()
        {
            ApplyFrameRate(true);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            ApplyFrameRate(hasFocus);
        }

        private void ApplyFrameRate(bool hasFocus)
        {
            // vSync overrides targetFrameRate, so only use it while focused.
            QualitySettings.vSyncCount = hasFocus && useVSync ? 1 : 0;
            Application.targetFrameRate = hasFocus ? focusedFrameRate : unfocusedFrameRate;
        }
    }
}
