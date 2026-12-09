using UnityEngine;
using UnityEngine.Rendering;

namespace CountingStar.Sky
{
    /// <summary>
    /// A body at "infinite" distance (Sun, Moon): before each camera renders, it is placed at
    /// camera position + direction × distance and scaled to its angular diameter, so it shows
    /// no parallax wherever the player walks. Works for every camera (game, scene view, later
    /// the telescope). The planet itself still hides it when it is below the horizon.
    ///
    /// Template: <see cref="direction"/> is fixed for now. A future time system will set it
    /// from real Sun/Moon positions.
    /// </summary>
    [ExecuteAlways]
    public class CelestialBody : MonoBehaviour
    {
        [Tooltip("World-space direction from the observer towards the body.")]
        [SerializeField] Vector3 direction = Vector3.right;
        [Tooltip("Apparent diameter in degrees. Real Sun and Moon are both about 0.53°.")]
        [SerializeField, Range(0.05f, 20f)] float angularDiameter = 0.53f;
        [Tooltip("Render distance from the camera. Must be inside the camera's far clip plane " +
                 "and farther than the planet's diameter so the planet can occlude it.")]
        [SerializeField] float distance = 800f;
        [Tooltip("Optional directional light kept pointing away from this body (the Sun's light).")]
        [SerializeField] Light castLight;

        public Vector3 Direction
        {
            get => direction.normalized;
            set { direction = value; ApplyLight(); }
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            ApplyLight();
        }

        void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;

        void OnValidate() => ApplyLight();

        void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            Vector3 dir = Direction;
            transform.SetPositionAndRotation(cam.transform.position + dir * distance,
                Quaternion.LookRotation(-dir));
            float size = 2f * distance * Mathf.Tan(angularDiameter * 0.5f * Mathf.Deg2Rad);
            transform.localScale = Vector3.one * size;
        }

        void ApplyLight()
        {
            if (castLight != null && direction != Vector3.zero)
            {
                castLight.transform.rotation = Quaternion.LookRotation(-direction.normalized);
            }
        }
    }
}
