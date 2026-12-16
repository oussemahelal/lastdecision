using LastDecision.Controls;
using LastDecision.Core;
using Unity.Cinemachine;
using UnityEngine;

namespace LastDecision.Gameplay
{
    /// <summary>
    /// Turns touch drags and mouse drags into the orbit angles of a Cinemachine third-person camera.
    /// Cinemachine handles following, framing and keeping the camera out of walls.
    /// </summary>
    [RequireComponent(typeof(CinemachineOrbitalFollow))]
    [DisallowMultipleComponent]
    public sealed class CameraLookController : MonoBehaviour
    {
        [SerializeField] private CameraConfigSO config;
        [SerializeField, Tooltip("Screen area that rotates the camera on touch devices. Optional.")]
        private TouchLookZone touchLookZone;

        private CinemachineOrbitalFollow orbit;
        private InputService input;

        private void Awake()
        {
            orbit = GetComponent<CinemachineOrbitalFollow>();
            if (config == null)
            {
                Debug.LogError($"CameraLookController '{name}': camera config is not assigned.", this);
                enabled = false;
                return;
            }

            ApplyConfig();
        }

        private void OnEnable()
        {
            input = GameRoot.Instance != null ? GameRoot.Instance.Input : null;
            if (input == null)
                Debug.LogError($"CameraLookController '{name}': GameRoot input is missing. Start the game from the Boot scene.", this);
        }

        private void OnDisable() => input = null;

        private void Update()
        {
            Vector2 touchDelta = touchLookZone != null ? touchLookZone.ConsumeDelta() : Vector2.zero;
            if (!GameRoot.IsGameplayActive)
                return;

            float pixelsToScreen = 1f / Mathf.Max(1, Screen.height);
            Vector2 degrees = touchDelta * (pixelsToScreen * config.touchDegreesPerScreenHeight);
            if (input != null)
                degrees += input.Look.ReadValue<Vector2>() * (pixelsToScreen * config.mouseDegreesPerScreenHeight);

            if (degrees == Vector2.zero)
                return;

            Rotate(degrees.x, config.invertVertical ? degrees.y : -degrees.y);
        }

        /// <summary>Orbits the camera: positive yaw turns right, positive pitch raises the camera.</summary>
        public void Rotate(float yawDegrees, float pitchDegrees)
        {
            orbit.HorizontalAxis.Value += yawDegrees;
            orbit.HorizontalAxis.Value = orbit.HorizontalAxis.ClampValue(orbit.HorizontalAxis.Value);
            orbit.VerticalAxis.Value += pitchDegrees;
            orbit.VerticalAxis.Value = orbit.VerticalAxis.ClampValue(orbit.VerticalAxis.Value);
        }

        private void ApplyConfig()
        {
            orbit.Radius = config.distance;
            orbit.VerticalAxis.Range = config.pitchRange;
            orbit.VerticalAxis.Center = Mathf.Clamp(config.startPitch, config.pitchRange.x, config.pitchRange.y);
            orbit.VerticalAxis.Value = orbit.VerticalAxis.Center;
        }
    }
}
