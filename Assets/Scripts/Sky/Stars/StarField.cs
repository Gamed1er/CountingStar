using UnityEngine;

namespace CountingStar.Sky.Stars
{
    /// <summary>
    /// The star catalog in the sky, and the magnitude limits that decide what can be seen (planets use
    /// the same limits). Holds the per-star "lit" state; gameplay code changes it through <see cref="SetLit"/>.
    /// </summary>
    public class StarField : MonoBehaviour
    {
        /// <summary>Faintest magnitude of the unaided eye under a perfectly dark sky.</summary>
        const float DarkSkyNakedEyeLimit = 6f;

        [SerializeField] TextAsset catalogAsset;
        [SerializeField] Material material;

        [Tooltip("Faintest magnitude the player's eyes / equipment can see. Star size and brightness are scaled against this.")]
        [SerializeField] float limitingMagnitude = 2.5f;
        [Tooltip("Stars fade out over this many magnitudes before reaching the visible limit, instead of popping. " +
                 "Nothing fainter than the limit is drawn, so every star on screen can be targeted.")]
        [SerializeField] float fadeRange = 0.3f;
        [Tooltip("Atmospheric extinction: magnitudes lost per extra air mass. Earth: about 0.2 (high, dry site) to 0.3. " +
                 "0.25 dims a star by ~0.25 mag at 30° altitude, ~1.2 at 10°, ~2.3 at 5°.")]
        [SerializeField, Range(0f, 1f)] float extinction = 0.25f;
        [Tooltip("Must be inside the camera far clip and beyond the planet's diameter.")]
        [SerializeField] float renderDistance = 900f;

        SkyPointRenderer points;
        Vector3 observerUp = Vector3.up;
        float horizonDip;

        public StarCatalog Catalog { get; private set; }
        public Material Material => material;
        public float RenderDistance => renderDistance;

        /// <summary>Equipment limit (naked eye, telescope ...).</summary>
        public float LimitingMagnitude { get => limitingMagnitude; set => limitingMagnitude = value; }
        /// <summary>Naked-eye limit set by sky brightness (DayNightCycle; later light pollution). No limit by default.</summary>
        public float SkyLimitingMagnitude { get; set; } = float.PositiveInfinity;
        /// <summary>
        /// Faintest magnitude actually visible and observable: the stricter of the two limits.
        /// Equipment that reaches beyond the naked eye also sees that much deeper through any sky.
        /// </summary>
        public float EffectiveLimit => Mathf.Min(limitingMagnitude,
            SkyLimitingMagnitude + Mathf.Max(0f, limitingMagnitude - DarkSkyNakedEyeLimit));
        /// <summary>Catalog index of the star to draw a target ring around, or −1.</summary>
        public int Highlight { get => points.Highlight; set => points.Highlight = value; }
        /// <summary>Limits and atmosphere right now; decides what is drawn and what can be targeted (planets too).</summary>
        public SkyVisibility Visibility =>
            new(limitingMagnitude, EffectiveLimit, fadeRange, extinction, observerUp, horizonDip);
        /// <summary>
        /// Stars that could be visible are indices [0, CandidateCount): the catalog is sorted brightest first
        /// and the atmosphere only dims. Check each one with <see cref="IsVisible"/>.
        /// </summary>
        public int CandidateCount => Catalog.CountBrighterThan(EffectiveLimit);

        void Awake()
        {
            Catalog = StarCatalog.Load(catalogAsset);
            points = new SkyPointRenderer(Catalog.Count);
            for (int i = 0; i < Catalog.Count; i++)
            {
                points.SetPoint(i, Catalog.Direction[i], Catalog.Magnitude[i], StarCatalog.ColorFromBv(Catalog.ColorIndex[i]));
            }
        }

        void OnDestroy() => points?.Dispose();

        void Update() => points.Draw(material, CandidateCount, Visibility, renderDistance);

        /// <summary>Where the observer stands (set by <see cref="DayNightCycle"/>), for the atmosphere.</summary>
        /// <param name="up">World-space local up.</param>
        /// <param name="dip">How far the visible horizon lies below the true horizontal, in degrees.</param>
        public void SetObserver(Vector3 up, float dip)
        {
            observerUp = up;
            horizonDip = dip;
        }

        /// <summary>Drawn (even faintly) and can be targeted right now.</summary>
        public bool IsVisible(int index) => Visibility.IsVisible(Catalog.Magnitude[index], WorldDirection(index));

        public bool IsLit(int index) => points.IsLit(index);

        /// <param name="flash">Play the light-up flash (false when restoring from a save).</param>
        public void SetLit(int index, bool lit, bool flash) => points.SetLit(index, lit, flash);

        /// <summary>Returns every star to its unlit look.</summary>
        public void ClearLit() => points.ClearLit();

        /// <summary>World-space direction from the observer to a star.</summary>
        public Vector3 WorldDirection(int index) => SkyOrientation.SkyToWorld(Catalog.Direction[index]);
    }
}
