using UnityEngine;

namespace CountingStar.Planet
{
    /// <summary>
    /// Fixed spherical gravity of the home planet. The game has exactly one planet,
    /// so the values are constants rather than per-object settings.
    /// </summary>
    public static class PlanetGravity
    {
        public static readonly Vector3 Center = Vector3.zero;
        public const float Radius = 200f;
        public const float Acceleration = 9.81f;

        /// <summary>Local "up" (away from the planet centre) at a world position.</summary>
        public static Vector3 UpAt(Vector3 position) => (position - Center).normalized;

        /// <summary>Gravity acceleration (m/s²) at a world position.</summary>
        public static Vector3 GravityAt(Vector3 position) => -UpAt(position) * Acceleration;

        /// <summary>Latitude/longitude in degrees of a world position, with +Y as the north pole.</summary>
        public static Vector2 LatLonAt(Vector3 position)
        {
            Vector3 up = UpAt(position);
            float lat = Mathf.Asin(Mathf.Clamp(up.y, -1f, 1f)) * Mathf.Rad2Deg;
            float lon = Mathf.Atan2(up.z, up.x) * Mathf.Rad2Deg;
            return new Vector2(lat, lon);
        }
    }
}
