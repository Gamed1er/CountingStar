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
    }
}
