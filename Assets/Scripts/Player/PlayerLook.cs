using UnityEngine;

namespace CountingStar.Player
{
    /// <summary>
    /// First-person look. Yaw rotates the head (a child of the upright body), pitch rotates the camera.
    /// Both are local rotations, so they stay correct wherever the player stands on the planet.
    /// </summary>
    public class PlayerLook : MonoBehaviour
    {
        [SerializeField] Transform head;
        [SerializeField] Transform cameraPivot;
        [Tooltip("Degrees per pixel of mouse movement.")]
        [SerializeField] float sensitivity = 0.1f;
        [SerializeField, Range(0f, 90f)] float pitchLimit = 89f;

        float yaw;
        float pitch;

        /// <summary>Scales mouse sensitivity, e.g. reduced while zoomed in.</summary>
        public float SensitivityMultiplier { get; set; } = 1f;

        void Start()
        {
            yaw = head.localEulerAngles.y;
            pitch = 0f;
            Apply();
        }

        public void AddLook(Vector2 delta)
        {
            float s = sensitivity * SensitivityMultiplier;
            yaw += delta.x * s;
            pitch = Mathf.Clamp(pitch - delta.y * s, -pitchLimit, pitchLimit);
            Apply();
        }

        void Apply()
        {
            head.localRotation = Quaternion.Euler(0f, yaw, 0f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
