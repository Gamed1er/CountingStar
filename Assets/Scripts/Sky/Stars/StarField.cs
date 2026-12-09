using System.Runtime.InteropServices;
using UnityEngine;

namespace CountingStar.Sky.Stars
{
    /// <summary>
    /// Draws the whole star catalog in one instanced draw call (Graphics.RenderPrimitives),
    /// with star data in GPU buffers. Like the Sun and Moon, stars are drawn around the camera at
    /// <see cref="renderDistance"/>, so there is no parallax and the planet hides stars below the horizon.
    /// Holds the per-star "lit" state on the GPU; gameplay code changes it through <see cref="SetLit"/>.
    /// </summary>
    public class StarField : MonoBehaviour
    {
        [SerializeField] TextAsset catalogAsset;
        [SerializeField] Material material;

        [Tooltip("Faintest magnitude the player's eyes / equipment can see. Star size and brightness are scaled against this.")]
        [SerializeField] float limitingMagnitude = 2.5f;
        [Tooltip("Stars up to this many magnitudes fainter than the limit fade out instead of popping.")]
        [SerializeField] float fadeRange = 0.3f;
        [Tooltip("Must be inside the camera far clip and beyond the planet's diameter.")]
        [SerializeField] float renderDistance = 900f;

        [StructLayout(LayoutKind.Sequential)]
        struct GpuStar
        {
            public Vector3 Direction;
            public float Magnitude;
            public Vector3 Color;
            public float Padding;
        }

        static readonly int StarsId = Shader.PropertyToID("_Stars");
        static readonly int StateId = Shader.PropertyToID("_StarState");
        static readonly int SkyRotationId = Shader.PropertyToID("_SkyRotation");
        static readonly int LimitId = Shader.PropertyToID("_Limit");
        static readonly int VisibleLimitId = Shader.PropertyToID("_VisibleLimit");
        static readonly int FadeRangeId = Shader.PropertyToID("_FadeRange");
        static readonly int DistanceId = Shader.PropertyToID("_Distance");
        static readonly int SkyTimeId = Shader.PropertyToID("_SkyTime");
        static readonly int HighlightId = Shader.PropertyToID("_Highlight");

        GraphicsBuffer starBuffer;
        GraphicsBuffer stateBuffer;
        Vector2[] state; // x: lit (0/1), y: time it was lit (for the flash)
        MaterialPropertyBlock props;

        public StarCatalog Catalog { get; private set; }
        /// <summary>Equipment limit (naked eye, telescope ...).</summary>
        public float LimitingMagnitude { get => limitingMagnitude; set => limitingMagnitude = value; }
        /// <summary>Limit set by sky brightness (DayNightCycle; later light pollution). No limit by default.</summary>
        public float SkyLimitingMagnitude { get; set; } = float.PositiveInfinity;
        /// <summary>Faintest magnitude actually visible and observable: the stricter of the two limits.</summary>
        public float EffectiveLimit => Mathf.Min(limitingMagnitude, SkyLimitingMagnitude);
        /// <summary>Catalog index of the star to draw a target ring around, or −1.</summary>
        public int Highlight { get; set; } = -1;
        /// <summary>Stars that are fully visible (magnitude ≤ effective limit) are indices [0, VisibleCount).</summary>
        public int VisibleCount => Catalog.CountBrighterThan(EffectiveLimit);

        void Awake()
        {
            Catalog = StarCatalog.Load(catalogAsset);

            var stars = new GpuStar[Catalog.Count];
            for (int i = 0; i < stars.Length; i++)
            {
                Color c = StarCatalog.ColorFromBv(Catalog.ColorIndex[i]);
                stars[i] = new GpuStar
                {
                    Direction = Catalog.Direction[i],
                    Magnitude = Catalog.Magnitude[i],
                    Color = new Vector3(c.r, c.g, c.b),
                };
            }
            starBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, stars.Length, Marshal.SizeOf<GpuStar>());
            starBuffer.SetData(stars);

            state = new Vector2[Catalog.Count];
            stateBuffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, state.Length, sizeof(float) * 2);
            stateBuffer.SetData(state);

            props = new MaterialPropertyBlock();
            props.SetBuffer(StarsId, starBuffer);
            props.SetBuffer(StateId, stateBuffer);
        }

        void OnDestroy()
        {
            starBuffer?.Release();
            stateBuffer?.Release();
        }

        void Update()
        {
            int drawCount = Catalog.CountBrighterThan(EffectiveLimit + fadeRange);
            if (drawCount == 0) return;

            props.SetMatrix(SkyRotationId, Matrix4x4.Rotate(SkyOrientation.Rotation));
            props.SetFloat(LimitId, limitingMagnitude);
            props.SetFloat(VisibleLimitId, EffectiveLimit);
            props.SetFloat(FadeRangeId, fadeRange);
            props.SetFloat(DistanceId, renderDistance);
            props.SetFloat(SkyTimeId, Time.time);
            props.SetInteger(HighlightId, Highlight);

            var rp = new RenderParams(material)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f),
                matProps = props,
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                receiveShadows = false,
            };
            Graphics.RenderPrimitives(rp, MeshTopology.Triangles, 6, drawCount);
        }

        public bool IsLit(int index) => state[index].x > 0.5f;

        /// <param name="flash">Play the light-up flash (false when restoring from a save).</param>
        public void SetLit(int index, bool lit, bool flash)
        {
            state[index] = new Vector2(lit ? 1f : 0f, flash ? Time.time : -1000f);
            stateBuffer.SetData(state, index, index, 1);
        }

        /// <summary>World-space direction from the observer to a star.</summary>
        public Vector3 WorldDirection(int index) => SkyOrientation.SkyToWorld(Catalog.Direction[index]);
    }
}
