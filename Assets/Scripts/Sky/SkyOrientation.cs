using UnityEngine;

namespace CountingStar.Sky
{
    /// <summary>
    /// Orientation of the celestial sphere relative to the world.
    /// Sky frame: +Y = north celestial pole, +X = RA 0h on the equator, +Z = RA 6h.
    /// With Rotation = identity the celestial north pole sits over the planet's north pole (+Y).
    /// A future time system will set <see cref="Rotation"/> from real sidereal time.
    /// </summary>
    public static class SkyOrientation
    {
        public static Quaternion Rotation { get; set; } = Quaternion.identity;

        /// <summary>Unit vector in the sky frame for equatorial coordinates (radians).</summary>
        public static Vector3 EquatorialToSky(float raRad, float decRad)
        {
            float cosDec = Mathf.Cos(decRad);
            // Swapping the right-handed Z (pole) into Unity's Y keeps the sky un-mirrored
            // in Unity's left-handed space: higher RA appears to the east.
            return new Vector3(cosDec * Mathf.Cos(raRad), Mathf.Sin(decRad), cosDec * Mathf.Sin(raRad));
        }

        public static Vector3 SkyToWorld(Vector3 skyDirection) => Rotation * skyDirection;
    }
}
