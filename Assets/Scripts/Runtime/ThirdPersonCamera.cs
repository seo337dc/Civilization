using UnityEngine;
using UnityEngine.InputSystem;

namespace Civ
{
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public float distance = 4.2f, minDistance = 0.8f, height = 1.55f, sensitivity = 0.12f;
        public float minPitch = -25f, maxPitch = 65f;
        public float yaw, pitch = 8f;
        public bool InputEnabled = true;
        public LayerMask collisionMask = ~(1 << 2);

        [Header("Cinematic override")]
        [Tooltip("0..1 slow drunken sway of the view (used when the player is freezing).")]
        public float sway;
        public bool cinematic;
        public Vector3 cinePos;
        public Quaternion cineRot = Quaternion.identity;
        [Tooltip("How fast the camera eases into the cinematic pose.")]
        public float cineLerp = 0.9f;
        [Tooltip("Keep the cursor locked during the cinematic (close-up mini games read the mouse).")]
        public bool cineLockCursor;

        float currentDist;
        bool cursorWanted = true;

        void Start() => currentDist = distance;

        void LateUpdate()
        {
            UpdateCursor();
            if (target == null) return;

            if (cinematic)
            {
                transform.position = Vector3.Lerp(transform.position, cinePos, Time.deltaTime * cineLerp);
                transform.rotation = Quaternion.Slerp(transform.rotation, cineRot, Time.deltaTime * cineLerp);
                return;
            }

            var mouse = Mouse.current;
            if (InputEnabled && !UIState.Modal && mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                var d = mouse.delta.ReadValue();
                yaw += d.x * sensitivity;
                pitch = Mathf.Clamp(pitch - d.y * sensitivity, minPitch, maxPitch);
            }

            var rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + Vector3.up * height;
            Vector3 dir = rot * Vector3.back;
            float want = distance;
            if (Physics.SphereCast(pivot, 0.25f, dir, out var hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
                want = Mathf.Max(minDistance, hit.distance - 0.05f);
            currentDist = want < currentDist ? want : Mathf.Lerp(currentDist, want, Time.deltaTime * 4f);

            transform.position = pivot + dir * currentDist;
            if (sway > 0.001f)
            {
                float tt = Time.time;
                rot *= Quaternion.Euler((Mathf.PerlinNoise(tt * 0.35f, 0f) - 0.5f) * 5f * sway, (Mathf.PerlinNoise(0f, tt * 0.3f) - 0.5f) * 7f * sway,
                    Mathf.Sin(tt * 0.6f) * 2.5f * sway);
            }
            transform.rotation = rot;
        }

        void UpdateCursor()
        {
            var kb = Keyboard.current;
            var m = Mouse.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !UIState.Modal && UIState.ClosedFrame != Time.frameCount) cursorWanted = false;
            if (m != null && m.leftButton.wasPressedThisFrame && !UIState.Modal) cursorWanted = true;
            bool lockIt = cursorWanted && (!cinematic || cineLockCursor) && !UIState.Modal;
            Cursor.lockState = lockIt ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockIt;
        }
    }
}
