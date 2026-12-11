using UnityEngine;

namespace CountingStar.Planet
{
    /// <summary>Compass directions and geographic positions on the planet.</summary>
    public static class LocalFrame
    {
        /// <summary>World position at a latitude/longitude (degrees) and height above the ground.</summary>
        public static Vector3 PositionAt(float latitude, float longitude, float height = 0f)
        {
            float lat = latitude * Mathf.Deg2Rad, lon = longitude * Mathf.Deg2Rad;
            var up = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
            return PlanetGravity.Center + up * (PlanetGravity.Radius + height);
        }

        /// <summary>Tangent direction towards the north pole. Arbitrary at the poles themselves.</summary>
        public static Vector3 NorthAt(Vector3 position)
        {
            Vector3 north = Vector3.ProjectOnPlane(Vector3.up, PlanetGravity.UpAt(position));
            return north.sqrMagnitude > 1e-8f ? north.normalized : Vector3.right;
        }

        /// <summary>Degrees clockwise from north [0, 360): 90 = east.</summary>
        public static float AzimuthOf(Vector3 direction, Vector3 position)
        {
            Vector3 north = NorthAt(position);
            Vector3 east = Vector3.Cross(PlanetGravity.UpAt(position), north);
            float azimuth = Mathf.Atan2(Vector3.Dot(direction, east), Vector3.Dot(direction, north)) * Mathf.Rad2Deg;
            return Mathf.Repeat(azimuth, 360f);
        }

        /// <summary>Degrees above the true horizontal (the visible horizon is ~7.5° lower).</summary>
        public static float AltitudeOf(Vector3 direction, Vector3 position) =>
            Mathf.Asin(Mathf.Clamp(Vector3.Dot(direction.normalized, PlanetGravity.UpAt(position)), -1f, 1f)) * Mathf.Rad2Deg;
    }
}
