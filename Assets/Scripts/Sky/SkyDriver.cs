using System;
using CosineKitty;
using CountingStar.Sky.SolarSystem;
using UnityEngine;

namespace CountingStar.Sky
{
    /// <summary>
    /// Turns the game time into the sky: rotates the celestial sphere and places the Sun, the Moon and
    /// the planets. Everything else (day and night, star visibility) follows from those.
    /// Play mode only; in edit mode the Sun and Moon keep the directions stored in the scene.
    /// </summary>
    [DefaultExecutionOrder(-100)] // after GameClock, before anything that reads the sky
    public class SkyDriver : MonoBehaviour
    {
        [SerializeField] GameClock clock;
        [SerializeField] CelestialBody sun;
        [SerializeField] CelestialBody moon;
        [SerializeField] PlanetField planets;

        // Bodies creep along the sphere, so they need far fewer updates than its daily turn.
        static readonly TimeSpan EphemerisStep = TimeSpan.FromSeconds(10);

        DateTime ephemerisUtc;
        Vector3 sunSky, moonSky;

        void Update()
        {
            AstroTime time = SkyEphemeris.TimeOf(clock.Utc);
            SkyOrientation.Rotation = SkyEphemeris.SkyRotation(time);

            if ((clock.Utc - ephemerisUtc).Duration() >= EphemerisStep)
            {
                ephemerisUtc = clock.Utc;
                sunSky = SkyEphemeris.SunDirection(time);
                moonSky = SkyEphemeris.MoonDirection(time);
                for (int i = 0; i < PlanetNames.Count; i++)
                {
                    var id = (PlanetId)i;
                    planets.SetPlanet(id, SkyEphemeris.PlanetDirection(id, time), SkyEphemeris.PlanetMagnitude(id, time));
                }
            }

            sun.Direction = SkyOrientation.SkyToWorld(sunSky);
            moon.Direction = SkyOrientation.SkyToWorld(moonSky);
        }
    }
}
