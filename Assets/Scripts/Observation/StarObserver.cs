using CountingStar.Planet;
using CountingStar.Player;
using CountingStar.Save;
using CountingStar.Sky.Stars;
using CountingStar.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CountingStar.Observation
{
    /// <summary>
    /// Manual observation. Hold Aim (right mouse) to zoom in and slow down; the visible star nearest
    /// the crosshair, within a tolerance, is targeted. Press Observe (left mouse) to light it.
    /// Lit stars are stored by Hipparcos number in the save file and restored on start.
    /// </summary>
    public class StarObserver : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] InputActionAsset actions;
        [SerializeField] StarField starField;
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

        InputAction aim, observe;

        public int TargetIndex { get; private set; } = -1;

        void Awake()
        {
            InputActionMap map = actions.FindActionMap("Player", true);
            aim = map.FindAction("Aim", true);
            observe = map.FindAction("Observe", true);
        }

        void Start()
        {
            RestoreLitStars();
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

            TargetIndex = aiming ? FindTarget() : -1;
            starField.Highlight = TargetIndex;

            if (TargetIndex >= 0 && observe.WasPressedThisFrame()) Observe(TargetIndex);
        }

        void Observe(int index)
        {
            if (starField.IsLit(index)) return;
            int hip = starField.Catalog.Hip[index];
            starField.SetLit(index, true, flash: true);
            SaveSystem.Current.litStars.Add(hip);
            SaveSystem.Save();
            Debug.Log($"Observed {starField.Catalog.DisplayName(index)} (mag {starField.Catalog.Magnitude[index]:0.00})");
        }

        void RestoreLitStars()
        {
            var lit = new System.Collections.Generic.HashSet<int>(SaveSystem.Current.litStars);
            StarCatalog catalog = starField.Catalog;
            for (int i = 0; i < catalog.Count; i++)
            {
                if (catalog.Hip[i] != 0 && lit.Contains(catalog.Hip[i])) starField.SetLit(i, true, flash: false);
            }
        }

        /// <summary>
        /// Nearest visible star to the view centre within the target radius, or −1.
        /// A linear scan is fine for thousands of stars; switch to a sky-grid index for the full catalog.
        /// </summary>
        int FindTarget()
        {
            Vector3 origin = viewCamera.transform.position;
            Vector3 forward = viewCamera.transform.forward;
            float minDot = Mathf.Cos(viewCamera.fieldOfView * targetRadiusFraction * Mathf.Deg2Rad);

            int best = -1;
            float bestDot = minDot;
            int count = starField.VisibleCount;
            int[] hip = starField.Catalog.Hip;
            for (int i = 0; i < count; i++)
            {
                // No HIP number = can't be saved. These are companions sharing a brighter star's
                // position (e.g. Gl 194B on Capella), so skipping them lets the main star be targeted.
                if (hip[i] == 0) continue;
                Vector3 dir = starField.WorldDirection(i);
                float dot = Vector3.Dot(dir, forward);
                if (dot > bestDot && !BlockedByPlanet(origin, dir))
                {
                    bestDot = dot;
                    best = i;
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
