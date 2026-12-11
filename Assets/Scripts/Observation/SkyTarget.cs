using CountingStar.Sky.SolarSystem;

namespace CountingStar.Observation
{
    /// <summary>What the player is aiming at: nothing (default), a star or a planet.</summary>
    public readonly struct SkyTarget
    {
        enum TargetKind { None, Star, Planet }

        readonly TargetKind kind;
        readonly int index;

        SkyTarget(TargetKind kind, int index) { this.kind = kind; this.index = index; }

        public static SkyTarget Star(int catalogIndex) => new(TargetKind.Star, catalogIndex);
        public static SkyTarget Planet(PlanetId id) => new(TargetKind.Planet, (int)id);

        /// <summary>Catalog index, or −1 if the target is not a star.</summary>
        public int StarIndex => kind == TargetKind.Star ? index : -1;
        /// <summary>(int)<see cref="PlanetId"/>, or −1 if the target is not a planet.</summary>
        public int PlanetIndex => kind == TargetKind.Planet ? index : -1;
    }
}
