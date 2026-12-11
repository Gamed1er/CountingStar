using System;
using CountingStar.Planet;
using CountingStar.Player;
using CountingStar.Save;
using CountingStar.Sky;
using CountingStar.Sky.SolarSystem;
using CountingStar.Sky.Stars;
using CountingStar.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CountingStar.Observation
{
    /// <summary>
    /// Manual observation. Hold Aim (right mouse) to zoom in and slow down; the visible star or
    /// planet nearest the crosshair, within a tolerance, is targeted. Press Observe (left mouse) to light it.
    /// Lit stars (by Hipparcos number) and planets are stored in the save file and restored on start.
    /// Cheat (Editor and development builds only): ResetStars (F9) clears everything lit, including
    /// the save, and sets the game time to now.
    /// </summary>
    public class StarObserver : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] InputActionAsset actions;
        [SerializeField] StarField starField;
        [SerializeField] PlanetField planetField;
        [SerializeField] GameClock clock;
        [SerializeField] Camera viewCamera;
        [SerializeField] PlayerMotor motor;
        [SerializeField] PlayerLook look;
        [SerializeField] Crosshair crosshair;

        [Header("Aiming")]
        [SerializeField] float normalFov = 60f;
        [SerializeField] float aimFov = 15f;
        [Tooltip("How fast the field of view eases between normal and aim (higher = snappier).")]
        [SerializeField] float zoomSharpness = 12f;
        [SerializeField, Range(0f, 1f)] float aimMoveMultiplier = 0.4f;
        [Tooltip("Targeting radius as a fraction of the vertical field of view (0.04 × 15° = 0.6°).")]
        [SerializeField] float targetRadiusFraction = 0.04f;

        InputAction aim, observe, resetStars;

        public SkyTarget Target { get; private set; }

        /// <summary>A star was lit for the first time (catalog index).</summary>
        public event Action<int> StarObserved;
        /// <summary>A planet was lit for the first time.</summary>
        public event Action<PlanetId> PlanetObserved;
        /// <summary>Everything lit was cleared by the cheat.</summary>
        public event Action StarsReset;

        void Awake()
        {
            InputActionMap map = actions.FindActionMap("Player", true);
            aim = map.FindAction("Aim", true);
            observe = map.FindAction("Observe", true);
            resetStars = map.FindAction("ResetStars", true);
        }

        void Start()
        {
            RestoreLit();
            viewCamera.fieldOfView = normalFov;
        }

        void Update()
        {
            bool aiming = Cursor.lockState == CursorLockMode.Locked && aim.IsPressed();

            float targetFov = aiming ? aimFov : normalFov;
            viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, targetFov, 1f - Mathf.Exp(-zoomSharpness * Time.deltaTime));
            motor.SpeedMultiplier = aiming ? aimMoveMultiplier : 1f;
            look.SensitivityMultiplier = viewCamera.fieldOfView / normalFov;
            crosshair.SetVisible(aiming);

            Target = aiming ? FindTarget() : default;
            starField.Highlight = Target.StarIndex;
            planetField.Highlight = Target.PlanetIndex;

            if (observe.WasPressedThisFrame())
            {
                if (Target.StarIndex >= 0) ObserveStar(Target.StarIndex);
                else if (Target.PlanetIndex >= 0) ObservePlanet((PlanetId)Target.PlanetIndex);
            }
            if (Debug.isDebugBuild && resetStars.WasPressedThisFrame()) ResetStars();
        }

        void ObserveStar(int index)
        {
            if (starField.IsLit(index)) return;
            int hip = starField.Catalog.Hip[index];
            starField.SetLit(index, true, flash: true);
            SaveSystem.Current.litStars.Add(hip);
            SaveSystem.Save();
            StarObserved?.Invoke(index);
        }

        void ObservePlanet(PlanetId id)
        {
            if (planetField.IsLit(id)) return;
            planetField.SetLit(id, true, flash: true);
            SaveSystem.Current.litPlanets.Add(id.ToString());
            SaveSystem.Save();
            PlanetObserved?.Invoke(id);
        }

        void ResetStars()
        {
            starField.ClearLit();
            planetField.ClearLit();
            clock.ResetToNow();
            SaveSystem.Current.litStars.Clear();
            SaveSystem.Current.litPlanets.Clear();
            SaveSystem.Save();
            StarsReset?.Invoke();
        }

        void RestoreLit()
        {
            foreach (string name in SaveSystem.Current.litPlanets)
            {
                if (Enum.TryParse(name, out PlanetId id)) planetField.SetLit(id, true, flash: false);
            }

            var lit = new System.Collections.Generic.HashSet<int>(SaveSystem.Current.litStars);
            StarCatalog catalog = starField.Catalog;
            for (int i = 0; i < catalog.Count; i++)
            {
                if (catalog.Hip[i] != 0 && lit.Contains(catalog.Hip[i])) starField.SetLit(i, true, flash: false);
            }
        }

        /// <summary>
        /// Nearest visible star or planet to the view centre within the target radius.
        /// A linear scan is fine for thousands of stars; switch to a sky-grid index for the full catalog.
        /// </summary>
        SkyTarget FindTarget()
        {
            Vector3 origin = viewCamera.transform.position;
            Vector3 forward = viewCamera.transform.forward;
            float minDot = Mathf.Cos(viewCamera.fieldOfView * targetRadiusFraction * Mathf.Deg2Rad);

            // Same test as drawing: anything on screen can be targeted, nothing else can.
            SkyVisibility visibility = starField.Visibility;
            SkyTarget best = default;
            float bestDot = minDot;
            int count = starField.CandidateCount;
            int[] hip = starField.Catalog.Hip;
            float[] magnitude = starField.Catalog.Magnitude;
            for (int i = 0; i < count; i++)
            {
                // No HIP number = can't be saved. These are companions sharing a brighter star's
                // position (e.g. Gl 194B on Capella), so skipping them lets the main star be targeted.
                if (hip[i] == 0) continue;
                Vector3 dir = starField.WorldDirection(i);
                float dot = Vector3.Dot(dir, forward);
                if (dot > bestDot && visibility.IsVisible(magnitude[i], dir) && !BlockedByPlanet(origin, dir))
                {
                    bestDot = dot;
                    best = SkyTarget.Star(i);
                }
            }
            for (int i = 0; i < PlanetNames.Count; i++)
            {
                var id = (PlanetId)i;
                if (!planetField.IsVisible(id)) continue;
                Vector3 dir = planetField.WorldDirection(id);
                float dot = Vector3.Dot(dir, forward);
                if (dot > bestDot && !BlockedByPlanet(origin, dir))
                {
                    bestDot = dot;
                    best = SkyTarget.Planet(id);
                }
            }
            return best;
        }

        static bool BlockedByPlanet(Vector3 origin, Vector3 dir)
        {
            Vector3 oc = origin - PlanetGravity.Center;
            float b = Vector3.Dot(oc, dir);
            float c = oc.sqrMagnitude - PlanetGravity.Radius * PlanetGravity.Radius;
            return b < 0f && b * b - c > 0f;
        }
    }
}
