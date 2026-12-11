using System;
using System.Collections.Generic;

namespace CountingStar.Save
{
    /// <summary>
    /// Everything that persists between sessions, serialized as JSON by <see cref="SaveSystem"/>.
    /// Add new fields with defaults so older save files still load.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        /// <summary>Hipparcos numbers of stars the player has observed (lit).</summary>
        public List<int> litStars = new();

        /// <summary>Names (PlanetId) of planets the player has observed.</summary>
        public List<string> litPlanets = new();

        /// <summary>Game date and time (DateTime ticks, UTC). 0 = the game has not been entered yet.</summary>
        public long gameUtcTicks;

        /// <summary>Game time follows the real clock.</summary>
        public bool syncWithReality;
    }
}
