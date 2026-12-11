using UnityEngine;

namespace CountingStar.Sky
{
    /// <summary>
    /// What can be seen in the sky right now: the magnitude limits, and how much the atmosphere dims a
    /// point at a given altitude. The one source of truth for "visible" and "can be targeted", so a point
    /// that can be seen can always be targeted.
    ///
    /// <b>StarField.shader repeats <see cref="AirMass"/> and <see cref="ApparentMagnitude"/>; change both together.</b>
    /// </summary>
    public readonly struct SkyVisibility
    {
        /// <summary>Equipment limit; point size and brightness are scaled against it.</summary>
        public readonly float EquipmentLimit;
        /// <summary>Faintest apparent magnitude visible now. Points fade out over <see cref="FadeRange"/> before reaching it.</summary>
        public readonly float VisibleLimit;
        public readonly float FadeRange;
        /// <summary>Extinction coefficient: magnitudes lost per extra air mass (zenith = 1 air mass = no loss).</summary>
        public readonly float Extinction;
        /// <summary>World-space local up at the observer.</summary>
        public readonly Vector3 ObserverUp;
        /// <summary>How far the visible horizon lies below the true horizontal, in degrees.</summary>
        public readonly float HorizonDip;

        public SkyVisibility(float equipmentLimit, float visibleLimit, float fadeRange, float extinction,
            Vector3 observerUp, float horizonDip)
        {
            EquipmentLimit = equipmentLimit;
            VisibleLimit = visibleLimit;
            FadeRange = fadeRange;
            Extinction = extinction;
            ObserverUp = observerUp;
            HorizonDip = horizonDip;
        }

        /// <summary>
        /// Relative air mass (1 at the zenith, about 38 at the horizon), Kasten &amp; Young (1989).
        /// Altitude is measured from the <b>apparent</b> horizon, so the planet's horizon behaves like Earth's.
        /// </summary>
        public static float AirMass(float apparentAltitudeDeg)
        {
            float h = Mathf.Max(apparentAltitudeDeg, 0f);
            return 1f / (Mathf.Sin(h * Mathf.Deg2Rad) + 0.50572f * Mathf.Pow(h + 6.07995f, -1.6364f));
        }

        /// <summary>Altitude above the apparent horizon, in degrees.</summary>
        public float ApparentAltitude(Vector3 worldDirection) =>
            Mathf.Asin(Mathf.Clamp(Vector3.Dot(worldDirection, ObserverUp), -1f, 1f)) * Mathf.Rad2Deg + HorizonDip;

        /// <summary>Magnitude after the atmosphere: catalog magnitude at the zenith, fainter towards the horizon.</summary>
        public float ApparentMagnitude(float magnitude, Vector3 worldDirection) =>
            magnitude + Extinction * Mathf.Max(0f, AirMass(ApparentAltitude(worldDirection)) - 1f);

        /// <summary>Drawn (even faintly) and can be targeted.</summary>
        public bool IsVisible(float magnitude, Vector3 worldDirection) =>
            ApparentMagnitude(magnitude, worldDirection) < VisibleLimit;
    }
}
