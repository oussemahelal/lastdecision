using UnityEngine;

namespace LastDecision.Gameplay
{
    [CreateAssetMenu(fileName = "CameraConfig", menuName = "LastDecision/Camera Config")]
    public sealed class CameraConfigSO : ScriptableObject
    {
        [Header("Orbit")]
        [Tooltip("Distance from the camera target in metres, before obstacles pull the camera in.")]
        [Min(0.5f)] public float distance = 4.5f;
        [Tooltip("Lowest and highest vertical angle in degrees. Negative looks up from below.")]
        public Vector2 pitchRange = new(-10f, 60f);
        [Tooltip("Vertical angle the camera starts at, in degrees.")]
        public float startPitch = 20f;

        [Header("Sensitivity")]
        [Tooltip("Degrees turned when a finger drags the full screen height. Independent of screen resolution.")]
        [Min(0f)] public float touchDegreesPerScreenHeight = 220f;
        [Tooltip("Degrees turned when the mouse drags the full screen height.")]
        [Min(0f)] public float mouseDegreesPerScreenHeight = 300f;
        public bool invertVertical;
    }
}
