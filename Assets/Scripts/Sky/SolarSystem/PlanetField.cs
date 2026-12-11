using CountingStar.Sky.Stars;
using UnityEngine;

namespace CountingStar.Sky.SolarSystem
{
    /// <summary>
    /// The planets in the sky, drawn like stars and under the same magnitude limits as the
    /// <see cref="StarField"/>. <see cref="SkyDriver"/> moves them. At the current zoom they are only
    /// points (Jupiter is under a pixel wide); discs and rings need the telescope.
    /// </summary>
    public class PlanetField : MonoBehaviour
    {
        [Tooltip("Source of the material and the magnitude limits.")]
        [SerializeField] StarField starField;
        [Tooltip("Colour once observed: Mercury, Venus, Mars, Jupiter, Saturn, Uranus, Neptune.")]
        [SerializeField] Color[] colors =
        {
            new(0.85f, 0.80f, 0.75f),
            new(1.00f, 0.97f, 0.88f),
            new(1.00f, 0.50f, 0.28f),
            new(1.00f, 0.90f, 0.74f),
            new(1.00f, 0.84f, 0.52f),
            new(0.60f, 0.93f, 0.95f),
            new(0.42f, 0.60f, 1.00f),
        };
        [Tooltip("Twinkle compared with stars (1 = same). Planets are discs, not points, so they shine " +
                 "steadily: a classic way to tell them from stars.")]
        [SerializeField, Range(0f, 1f)] float twinkle = 0f;

        readonly Vector3[] directions = new Vector3[PlanetNames.Count];
        readonly float[] magnitudes = new float[PlanetNames.Count];
        SkyPointRenderer points;

        /// <summary>Index of the planet to draw a target ring around, or −1.</summary>
        public int Highlight { get => points.Highlight; set => points.Highlight = value; }

        void Awake() => points = new SkyPointRenderer(PlanetNames.Count);

        void OnDestroy() => points?.Dispose();

        void Update()
        {
            points.TwinkleScale = twinkle;
            points.Draw(starField.Material, PlanetNames.Count, starField.Visibility, starField.RenderDistance);
        }

        public void SetPlanet(PlanetId id, Vector3 skyDirection, float magnitude)
        {
            directions[(int)id] = skyDirection;
            magnitudes[(int)id] = magnitude;
            points.SetPoint((int)id, skyDirection, magnitude, colors[(int)id]);
        }

        public float MagnitudeOf(PlanetId id) => magnitudes[(int)id];

        /// <summary>Drawn (even faintly) and can be targeted right now: limits and atmosphere (it may still be below the horizon).</summary>
        public bool IsVisible(PlanetId id) => starField.Visibility.IsVisible(magnitudes[(int)id], WorldDirection(id));

        /// <summary>Magnitude after the atmosphere at the planet's current altitude.</summary>
        public float ApparentMagnitudeOf(PlanetId id) =>
            starField.Visibility.ApparentMagnitude(magnitudes[(int)id], WorldDirection(id));

        /// <summary>World-space direction from the observer to a planet.</summary>
        public Vector3 WorldDirection(PlanetId id) => SkyOrientation.SkyToWorld(directions[(int)id]);

        public bool IsLit(PlanetId id) => points.IsLit((int)id);

        /// <param name="flash">Play the light-up flash (false when restoring from a save).</param>
        public void SetLit(PlanetId id, bool lit, bool flash) => points.SetLit((int)id, lit, flash);

        /// <summary>Returns every planet to its unlit look.</summary>
        public void ClearLit() => points.ClearLit();
    }
}
