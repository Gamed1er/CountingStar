namespace CountingStar.Sky.SolarSystem
{
    /// <summary>
    /// Planets that can appear in the sky. Earth is missing on purpose: in the story it is hidden
    /// behind the Sun and can never be seen. The names are stored in the save file.
    /// </summary>
    public enum PlanetId { Mercury, Venus, Mars, Jupiter, Saturn, Uranus, Neptune }

    public static class PlanetNames
    {
        public const int Count = 7;

        static readonly string[] Chinese = { "水星", "金星", "火星", "木星", "土星", "天王星", "海王星" };

        public static string ChineseOf(PlanetId id) => Chinese[(int)id];

        /// <summary>"Chinese／English", like star titles.</summary>
        public static string TitleOf(PlanetId id) => $"{ChineseOf(id)}／{id}";
    }
}
