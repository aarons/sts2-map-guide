using MegaCrit.Sts2.Core.Map;

namespace MapGuide.MapGuideCode;

// Stable bits for the saved preference; do not depend on the game's enum values.
internal static class MapEncounterFilter
{
    public const int All = (1 << 6) - 1;

    public static int Bit(MapPointType type) => type switch
    {
        MapPointType.Unknown => 1 << 0,
        MapPointType.Shop => 1 << 1,
        MapPointType.Treasure => 1 << 2,
        MapPointType.RestSite => 1 << 3,
        MapPointType.Monster => 1 << 4,
        MapPointType.Elite => 1 << 5,
        _ => 0,
    };

    public static bool Includes(int mask, MapPointType type) => (mask & Bit(type)) != 0;
}
