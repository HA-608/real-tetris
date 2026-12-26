using System.Collections;
using TetrisLeaderboard.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace TetrisLeaderboard.Environment
{
    /// <summary>
    /// Smoothly orbits, zooms, and transitions the main camera between
    /// Overview, Podium Focus, and Player Statistics arena views.
    /// </summary>
    public class CameraRigController : MonoBehaviour
    {
        [Header("Presets")]
        [SerializeField] private Vector3 overviewPosition = new Vector3(0f, 4.2f, -10.8f);
        [SerializeField] private Vector3 overviewLookAt = new Vector3(0f, 1.8f, 0f);

        [SerializeField] private Vector3 statsPosition = new Vector3(11.5f, 3.6f, -8.5f);
        [SerializeField] private Vector3 statsLookAt = new Vector3(11.5f, 1.5f, 0f);

        [Header("Orbit Controls")]
        [SerializeField] private float orbitSensitivity = 0.25f;
        [SerializeField] private float zoomSpeed = 2.0f;
        [SerializeField] private float minDistance = 5.0f;
        [SerializeField] private float maxDistance = 16.0f;
        [SerializeField] private float transitionDuration = 0.85f;
        [SerializeField] private float idleSwayAmplitude = 0.35f;
        [SerializeField] private float idleSwaySpeed = 0.35f;

        private Coroutine transitionRoutine;
        private Vector3 targetPosition;
        private Vector3 targetLookAt;
        private float orbitYawOffset = 0f;
        private float orbitPitchOffset = 0f;
        private float zoomDistanceOffset = 0f;
        private bool isDragging = false;
        private Vector3 lastMousePos;

        private void Awake()
        {
            targetPosition = overviewPosition;
            targetLookAt = overviewLookAt;
            transform.position = overviewPosition;
            transform.LookAt(overviewLookAt);
        }

        public void TransitionTo(LeaderboardViewMode mode, Transform focusTarget = null)
        {
            orbitYawOffset = 0f;
            orbitPitchOffset = 0f;
            zoomDistanceOffset = 0f;

            Vector3 destPos = overviewPosition;
            Vector3 destLook = overviewLookAt;

            if (mode == LeaderboardViewMode.PlayerStats)
            {
                destPos = statsPosition;
                destLook = statsLookAt;
            }
            else if (mode == LeaderboardViewMode.PodiumFocus && focusTarget != null)
            {
                destLook = focusTarget.position + Vector3.up * 2.2f;
                destPos = destLook + new Vector3(0f, 1.4f, -6.2f);
            }

            if (transitionRoutine != null) StopCoroutine(transitionRoutine);
            transitionRoutine = StartCoroutine(SmoothTransitionRoutine(destPos, destLook));
        }

        private IEnumerator SmoothTransitionRoutine(Vector3 destPos, Vector3 destLook)
        {
            Vector3 startPos = transform.position;
            Vector3 startLook = targetLookAt;
            float elapsed = 0f;

            while (elapsed < transitionDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / transitionDuration);
                float eased = t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f; // EaseInOutCubic
                targetPosition = Vector3.Lerp(startPos, destPos, eased);
                targetLookAt = Vector3.Lerp(startLook, destLook, eased);
                transform.position = targetPosition;
                transform.LookAt(targetLookAt);
                yield return null;
            }

            targetPosition = destPos;
            targetLookAt = destLook;
            transitionRoutine = null;
        }

        private void LateUpdate()
        {
            if (transitionRoutine != null) return;

            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            if (!overUI && Input.GetMouseButtonDown(1))
            {
                isDragging = true;
                lastMousePos = Input.mousePosition;
            }
            if (Input.GetMouseButtonUp(1))
            {
                isDragging = false;
            }

            if (isDragging)
            {
                Vector3 delta = Input.mousePosition - lastMousePos;
                lastMousePos = Input.mousePosition;
                orbitYawOffset = Mathf.Clamp(orbitYawOffset + delta.x * orbitSensitivity, -38f, 38f);
                orbitPitchOffset = Mathf.Clamp(orbitPitchOffset - delta.y * orbitSensitivity, -12f, 20f);
            }

            if (!overUI)
            {
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.001f)
                {
                    zoomDistanceOffset -= scroll * zoomSpeed;
                }
            }

            Vector3 baseOffset = targetPosition - targetLookAt;
            float baseDist = baseOffset.magnitude;
            float clampedDist = Mathf.Clamp(baseDist + zoomDistanceOffset, minDistance, maxDistance);
            zoomDistanceOffset = clampedDist - baseDist;

            Quaternion orbit = Quaternion.Euler(orbitPitchOffset, orbitYawOffset, 0f);
            Vector3 desiredOffset = orbit * baseOffset.normalized * clampedDist;

            float sway = isDragging ? 0f : Mathf.Sin(Time.time * idleSwaySpeed) * idleSwayAmplitude;
            Vector3 desiredPos = targetLookAt + desiredOffset + new Vector3(sway, 0f, 0f);

            transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * 6f);
            transform.LookAt(targetLookAt);
        }
    }
}
