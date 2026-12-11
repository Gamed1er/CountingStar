using CountingStar.Planet;
using CountingStar.Sky.Stars;
using UnityEngine;

namespace CountingStar.Sky
{
    /// <summary>Twilight phases by the Sun's apparent altitude (astronomical definitions).</summary>
    public enum SkyPhase
    {
        Day,                  // Sun above the apparent horizon
        CivilTwilight,        //   0° to  −6°
        NauticalTwilight,     //  −6° to −12°
        AstronomicalTwilight, // −12° to −18°
        Night,                // below −18°
    }

    /// <summary>
    /// Drives sky colour, ambient light, sunlight colour, Sun disc tint and star visibility from
    /// the Sun's altitude at the observer. No separate clock: day and night depend on where the
    /// player stands relative to the Sun, which SkyDriver moves.
    ///
    /// Altitudes are measured from the <b>apparent horizon</b>: on a 200 m planet the horizon seen
    /// from eye height sits ~7.5° below the true horizontal (the "dip"), so "sunset" is the moment
    /// the Sun disappears behind the planet's edge.
    ///
    /// The observer is projected onto the planet's surface and raised by a fixed eye height, so
    /// jumping (which shifts the real horizon by over 2°) does not change the sky.
    /// </summary>
    [ExecuteAlways]
    public class DayNightCycle : MonoBehaviour
    {
        /// <summary>Gradients run from this apparent altitude (time 0) ...</summary>
        public const float GradientMinAltitude = -18f;
        /// <summary>... to this one (time 1). −6° → 0.4, 0° → 0.6, +6° → 0.8.</summary>
        public const float GradientMaxAltitude = 12f;

        [SerializeField] CelestialBody sun;
        [SerializeField] Light sunLight;
        [SerializeField] Renderer sunDisc;
        [SerializeField] StarField starField;
        [Tooltip("Where altitudes are measured. Defaults to the main camera.")]
        [SerializeField] Transform observer;
        [Tooltip("Fixed height above the ground (m) used for the horizon dip. Match the standing camera height.")]
        [SerializeField, Min(0f)] float eyeHeight = 1.7f;

        [Header("Gradients: time 0 = −18°, 0.4 = −6°, 0.6 = 0° (sunset), 1 = +12° apparent altitude")]
        [SerializeField] Gradient zenithColor = Grad(
            (-18, C(0, 0, 0)), (-12, C(0.01f, 0.015f, 0.035f)), (-6, C(0.04f, 0.07f, 0.16f)),
            (0, C(0.13f, 0.24f, 0.45f)), (6, C(0.2f, 0.4f, 0.75f)), (12, C(0.22f, 0.45f, 0.85f)));
        [SerializeField] Gradient horizonColor = Grad(
            (-18, C(0, 0, 0)), (-12, C(0.025f, 0.025f, 0.045f)), (-6, C(0.16f, 0.13f, 0.2f)),
            (0, C(0.68f, 0.45f, 0.36f)), (6, C(0.65f, 0.75f, 0.88f)), (12, C(0.7f, 0.82f, 0.95f)));
        [Tooltip("Glow along the horizon towards the Sun, plus the halo around the disc.")]
        [SerializeField] Gradient glowColor = Grad(
            (-18, C(0, 0, 0)), (-12, C(0.06f, 0.025f, 0.01f)), (-6, C(0.5f, 0.18f, 0.06f)),
            (0, C(0.8f, 0.38f, 0.13f)), (6, C(0.5f, 0.42f, 0.3f)), (12, C(0.35f, 0.33f, 0.3f)));
        [Tooltip("Flat ambient light. Black at night: light comes only from the Moon and the player's own sources.")]
        [SerializeField] Gradient ambientColor = Grad(
            (-18, C(0, 0, 0)), (-12, C(0.004f, 0.005f, 0.008f)), (-6, C(0.04f, 0.045f, 0.07f)),
            (0, C(0.22f, 0.2f, 0.24f)), (6, C(0.4f, 0.43f, 0.5f)), (12, C(0.45f, 0.5f, 0.58f)));
        [SerializeField] Gradient sunLightColor = Grad(
            (0, C(1f, 0.6f, 0.35f)), (6, C(1f, 0.85f, 0.7f)), (12, C(1f, 0.96f, 0.9f)));
        [Tooltip("Multiplies the Sun material's colour.")]
        [SerializeField] Gradient sunDiscTint = Grad(
            (0, C(1f, 0.8f, 0.55f)), (4, C(1f, 0.92f, 0.78f)), (12, C(1f, 1f, 1f)));

        [Tooltip("Faintest magnitude the sky brightness allows. X: apparent Sun altitude (°), Y: magnitude.")]
        [SerializeField] AnimationCurve skyLimitingMagnitude = LinearCurve(
            (-18, 6f), (-15, 5.3f), (-12, 4.3f), (-9, 3f), (-6, 1.5f), (-3, -0.5f), (0, -3f), (2, -5f));

        static readonly int ZenithId = Shader.PropertyToID("_SkyZenithColor");
        static readonly int HorizonId = Shader.PropertyToID("_SkyHorizonColor");
        static readonly int GlowId = Shader.PropertyToID("_SkyGlowColor");
        static readonly int UpId = Shader.PropertyToID("_SkyUp");
        static readonly int SunDirId = Shader.PropertyToID("_SkySunDir");
        static readonly int SinDipId = Shader.PropertyToID("_SkySinDip");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        MaterialPropertyBlock discProps;
        Color discBaseColor = Color.white;

        /// <summary>Sun altitude above the apparent horizon, in degrees.</summary>
        public float SunAltitude { get; private set; }
        /// <summary>How far the visible horizon lies below the true horizontal, in degrees.</summary>
        public float HorizonDip { get; private set; }
        public SkyPhase Phase { get; private set; }
        /// <summary>Faintest magnitude the current sky brightness allows.</summary>
        public float SkyLimitingMagnitude { get; private set; }

        void OnEnable()
        {
            discProps = new MaterialPropertyBlock();
            if (sunDisc != null && sunDisc.sharedMaterial != null)
            {
                discBaseColor = sunDisc.sharedMaterial.GetColor(BaseColorId);
            }
            Apply();
        }

        void OnDisable()
        {
            if (sunDisc != null) sunDisc.SetPropertyBlock(null);
        }

        void LateUpdate() => Apply();

        void Apply()
        {
            if (sun == null) return;
            Transform obs = observer != null ? observer : (Camera.main != null ? Camera.main.transform : null);
            if (obs == null) return;

            Vector3 up = PlanetGravity.UpAt(obs.position);
            Vector3 sunDir = sun.Direction;

            // Fixed eye height, not the observer's real one: see the class summary.
            float dip = Mathf.Acos(PlanetGravity.Radius / (PlanetGravity.Radius + eyeHeight)) * Mathf.Rad2Deg;
            float trueAltitude = Mathf.Asin(Mathf.Clamp(Vector3.Dot(sunDir, up), -1f, 1f)) * Mathf.Rad2Deg;

            HorizonDip = dip;
            SunAltitude = trueAltitude + dip;
            Phase = PhaseOf(SunAltitude);
            SkyLimitingMagnitude = skyLimitingMagnitude.Evaluate(SunAltitude);

            float t = Mathf.InverseLerp(GradientMinAltitude, GradientMaxAltitude, SunAltitude);

            SetGlobalColor(ZenithId, zenithColor.Evaluate(t));
            SetGlobalColor(HorizonId, horizonColor.Evaluate(t));
            SetGlobalColor(GlowId, glowColor.Evaluate(t));
            Shader.SetGlobalVector(UpId, up);
            Shader.SetGlobalVector(SunDirId, sunDir);
            Shader.SetGlobalFloat(SinDipId, Mathf.Sin(dip * Mathf.Deg2Rad));

            Color ambient = ambientColor.Evaluate(t);
            if (RenderSettings.ambientLight != ambient) RenderSettings.ambientLight = ambient;

            if (sunLight != null) sunLight.color = sunLightColor.Evaluate(t);

            if (sunDisc != null)
            {
                discProps.SetColor(BaseColorId, discBaseColor * sunDiscTint.Evaluate(t));
                sunDisc.SetPropertyBlock(discProps);
            }

            if (starField != null)
            {
                starField.SkyLimitingMagnitude = SkyLimitingMagnitude;
                starField.SetObserver(up, dip);
            }
        }

        /// <summary>Gradients are authored in sRGB; the shader works in the project's colour space.</summary>
        static void SetGlobalColor(int id, Color c) =>
            Shader.SetGlobalVector(id, QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c);

        public static SkyPhase PhaseOf(float apparentAltitude) =>
            apparentAltitude > 0f ? SkyPhase.Day :
            apparentAltitude > -6f ? SkyPhase.CivilTwilight :
            apparentAltitude > -12f ? SkyPhase.NauticalTwilight :
            apparentAltitude > -18f ? SkyPhase.AstronomicalTwilight :
            SkyPhase.Night;

        // ---- default value helpers ----

        static Color C(float r, float g, float b) => new Color(r, g, b);

        static Gradient Grad(params (float altitude, Color color)[] keys)
        {
            var colorKeys = new GradientColorKey[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                float time = Mathf.InverseLerp(GradientMinAltitude, GradientMaxAltitude, keys[i].altitude);
                colorKeys[i] = new GradientColorKey(keys[i].color, time);
            }
            var g = new Gradient();
            g.SetKeys(colorKeys, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            return g;
        }

        static AnimationCurve LinearCurve(params (float x, float y)[] points)
        {
            var keys = new Keyframe[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                float inSlope = i > 0 ? Slope(points[i - 1], points[i]) : 0f;
                float outSlope = i < points.Length - 1 ? Slope(points[i], points[i + 1]) : 0f;
                keys[i] = new Keyframe(points[i].x, points[i].y, inSlope, outSlope);
            }
            return new AnimationCurve(keys);
        }

        static float Slope((float x, float y) a, (float x, float y) b) => (b.y - a.y) / (b.x - a.x);
    }
}
