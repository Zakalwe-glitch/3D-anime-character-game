using AnimeStudio.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AnimeStudio.Studio
{
    /// <summary>
    /// Orbit / pan / zoom camera for the creator and studio. Tuned for a
    /// MacBook trackpad as well as a mouse:
    ///   Orbit: left-drag (trackpad: click and drag)
    ///   Pan:   middle-drag, or Option + left-drag, or Shift + left-drag
    ///   Zoom:  scroll wheel (trackpad: two-finger swipe up/down)
    ///   F:     re-frame the focus target      R: reset view
    /// Allocation-free per frame.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class StudioOrbitCamera : MonoBehaviour
    {
        [Header("Focus")]
        [SerializeField] private Transform focusTarget;
        [SerializeField] private Vector3 focusOffset = Vector3.zero;

        [Header("Distance")]
        [SerializeField] private float defaultDistance = 2.4f;
        [SerializeField] private float minDistance = 0.25f;
        [SerializeField] private float maxDistance = 12f;

        [Header("Angles (degrees)")]
        [SerializeField] private float defaultYaw = 180f;
        [SerializeField] private float defaultPitch = 8f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 85f;

        [Header("Sensitivity")]
        [SerializeField] private float orbitSensitivity = 0.25f;
        [SerializeField] private float panSensitivity = 0.0015f;
        [SerializeField] private float zoomSensitivity = 0.12f;
        [SerializeField] private float maxScrollPerFrame = 10f;

        [Header("Smoothing")]
        [SerializeField, Range(0f, 0.5f)] private float smoothingTime = 0.06f;

        private float targetYaw;
        private float targetPitch;
        private float targetDistance;
        private Vector3 targetPivot;

        private float currentYaw;
        private float currentPitch;
        private float currentDistance;
        private Vector3 currentPivot;

        private float yawVelocity;
        private float pitchVelocity;
        private float distanceVelocity;
        private Vector3 pivotVelocity;

        // A drag that starts over the UI belongs to the UI until every button is released.
        private bool dragOwnedByInterface;
        private bool dragWasHeld;

        public Transform FocusTarget => focusTarget;

        private void Awake()
        {
            ResetView();
            SnapToTarget();
        }

        /// <summary>Set what the camera orbits and frame it at the given distance.</summary>
        public void SetFocusTarget(Transform target, Vector3 offset, float distance)
        {
            focusTarget = target;
            focusOffset = offset;
            defaultDistance = Mathf.Clamp(distance, minDistance, maxDistance);
            ResetView();
        }

        public void ResetView()
        {
            targetYaw = defaultYaw;
            targetPitch = defaultPitch;
            targetDistance = defaultDistance;
            targetPivot = ResolveFocusPoint();
        }

        public void FrameFocusTarget()
        {
            targetPivot = ResolveFocusPoint();
        }

        private void SnapToTarget()
        {
            currentYaw = targetYaw;
            currentPitch = targetPitch;
            currentDistance = targetDistance;
            currentPivot = targetPivot;
            ApplyTransform();
        }

        private Vector3 ResolveFocusPoint()
        {
            return focusTarget != null ? focusTarget.position + focusOffset : focusOffset;
        }

        private void LateUpdate()
        {
            ReadInput(out Vector2 pointerDelta, out float scrollDelta, out bool orbitHeld, out bool panHeld,
                out bool framePressed, out bool resetPressed);

            bool dragHeld = orbitHeld || panHeld;
            if (dragHeld && !dragWasHeld)
            {
                dragOwnedByInterface = InterfaceInputState.PointerOverInterface;
            }
            dragWasHeld = dragHeld;

            if (dragOwnedByInterface && dragHeld)
            {
                orbitHeld = false;
                panHeld = false;
            }
            if (InterfaceInputState.PointerOverInterface)
            {
                scrollDelta = 0f;
            }
            if (InterfaceInputState.KeyboardCapturedByInterface)
            {
                framePressed = false;
                resetPressed = false;
            }

            if (resetPressed) ResetView();
            if (framePressed) FrameFocusTarget();

            if (panHeld)
            {
                // Pan scales with distance so it feels the same at any zoom.
                float panScale = panSensitivity * targetDistance;
                Vector3 panOffset = (-transform.right * pointerDelta.x - transform.up * pointerDelta.y) * panScale;
                targetPivot += panOffset;
            }
            else if (orbitHeld)
            {
                targetYaw += pointerDelta.x * orbitSensitivity;
                targetPitch = Mathf.Clamp(targetPitch - pointerDelta.y * orbitSensitivity, minPitch, maxPitch);
            }

            if (scrollDelta != 0f)
            {
                float clampedScroll = Mathf.Clamp(scrollDelta, -maxScrollPerFrame, maxScrollPerFrame);
                targetDistance = Mathf.Clamp(targetDistance * Mathf.Exp(-clampedScroll * zoomSensitivity),
                    minDistance, maxDistance);
            }

            float deltaTime = Time.unscaledDeltaTime;
            currentYaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, ref yawVelocity, smoothingTime, Mathf.Infinity, deltaTime);
            currentPitch = Mathf.SmoothDamp(currentPitch, targetPitch, ref pitchVelocity, smoothingTime, Mathf.Infinity, deltaTime);
            currentDistance = Mathf.SmoothDamp(currentDistance, targetDistance, ref distanceVelocity, smoothingTime, Mathf.Infinity, deltaTime);
            currentPivot = Vector3.SmoothDamp(currentPivot, targetPivot, ref pivotVelocity, smoothingTime, Mathf.Infinity, deltaTime);

            ApplyTransform();
        }

        private void ApplyTransform()
        {
            Quaternion orbitRotation = Quaternion.Euler(currentPitch, currentYaw, 0f);
            transform.SetPositionAndRotation(
                currentPivot - orbitRotation * Vector3.forward * currentDistance,
                orbitRotation);
        }

        private static void ReadInput(out Vector2 pointerDelta, out float scrollDelta, out bool orbitHeld,
            out bool panHeld, out bool framePressed, out bool resetPressed)
        {
            pointerDelta = Vector2.zero;
            scrollDelta = 0f;
            orbitHeld = false;
            panHeld = false;
            framePressed = false;
            resetPressed = false;

#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            if (mouse != null)
            {
                // Input System reports pixel deltas; scale to match legacy axis units.
                pointerDelta = mouse.delta.ReadValue() * 0.5f;
                // Mouse wheels report about 120 per notch on some platforms; normalize large values.
                float rawScroll = mouse.scroll.ReadValue().y;
                scrollDelta = Mathf.Abs(rawScroll) >= 60f ? rawScroll / 120f : rawScroll;

                bool modifierHeld = keyboard != null &&
                    (keyboard.altKey.isPressed || keyboard.shiftKey.isPressed);
                bool leftHeld = mouse.leftButton.isPressed;
                panHeld = mouse.middleButton.isPressed || (leftHeld && modifierHeld);
                orbitHeld = leftHeld || mouse.rightButton.isPressed;
            }
            if (keyboard != null)
            {
                framePressed = keyboard.fKey.wasPressedThisFrame;
                resetPressed = keyboard.rKey.wasPressedThisFrame;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            pointerDelta = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 5f;
            scrollDelta = Input.mouseScrollDelta.y;
            bool modifierHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt) ||
                Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            bool leftHeld = Input.GetMouseButton(0);
            panHeld = Input.GetMouseButton(2) || (leftHeld && modifierHeld);
            orbitHeld = leftHeld || Input.GetMouseButton(1);
            framePressed = Input.GetKeyDown(KeyCode.F);
            resetPressed = Input.GetKeyDown(KeyCode.R);
#endif
        }
    }
}
