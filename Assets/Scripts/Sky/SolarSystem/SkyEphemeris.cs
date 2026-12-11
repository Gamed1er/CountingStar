using System;
using CosineKitty;
using UnityEngine;

namespace CountingStar.Sky.SolarSystem
{
    /// <summary>
    /// Where the Sun, Moon and planets are on a given date, from Astronomy Engine.
    /// The home planet's sky is <b>the same as Earth's on the same calendar date</b>: it sits on the far
    /// side of the Sun, but its calendar is also half a year off, so the two cancel out.
    /// Directions are unit vectors in the J2000 sky frame (see <see cref="SkyOrientation"/>), like the stars.
    /// </summary>
    public static class SkyEphemeris
    {
        static readonly DateTime J2000 = new(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        static readonly Body[] Bodies =
            { Body.Mercury, Body.Venus, Body.Mars, Body.Jupiter, Body.Saturn, Body.Uranus, Body.Neptune };

        public static AstroTime TimeOf(DateTime utc) => new((utc - J2000).TotalDays);

        public static Vector3 SunDirection(AstroTime time) => DirectionOf(Body.Sun, time);

        public static Vector3 MoonDirection(AstroTime time) => DirectionOf(Body.Moon, time);

        public static Vector3 PlanetDirection(PlanetId id, AstroTime time) => DirectionOf(Bodies[(int)id], time);

        /// <summary>Visual magnitude; lower is brighter.</summary>
        public static float PlanetMagnitude(PlanetId id, AstroTime time) =>
            (float)Astronomy.Illumination(Bodies[(int)id], time).mag;

        /// <summary>
        /// Sky frame (J2000) → world. The planet itself is static, so its daily turn and the slow
        /// precession of its axis are applied to the sky instead.
        /// </summary>
        public static Quaternion SkyRotation(AstroTime time)
        {
            RotationMatrix precession = Astronomy.Rotation_EQJ_EQD(time);
            double theta = Astronomy.SiderealTime(time) * Math.PI / 12.0;
            double cos = Math.Cos(theta), sin = Math.Sin(theta);

            // World longitude = right ascension − sidereal time.
            Vector3 ToWorld(double x, double y, double z)
            {
                AstroVector v = Astronomy.RotateVector(precession, new AstroVector(x, y, z, time));
                return new Vector3((float)(v.x * cos + v.y * sin), (float)v.z, (float)(v.y * cos - v.x * sin));
            }
            // Sky +Z is equatorial +Y (RA 6h); sky +Y is equatorial +Z (the pole).
            return Quaternion.LookRotation(ToWorld(0, 1, 0), ToWorld(0, 0, 1));
        }

        static Vector3 DirectionOf(Body body, AstroTime time)
        {
            AstroVector v = Astronomy.GeoVector(body, time, Aberration.Corrected);
            double length = v.Length();
            return new Vector3((float)(v.x / length), (float)(v.z / length), (float)(v.y / length));
        }
    }
}
