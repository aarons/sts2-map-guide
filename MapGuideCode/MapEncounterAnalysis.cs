using MegaCrit.Sts2.Core.Map;

namespace MapGuide.MapGuideCode;

internal static class MapEncounterAnalysis
{
    internal static EncounterCounts CountRowMaximums(
        MapPoint point,
        Dictionary<MapPoint, EncounterCounts> countsByPoint, Func<MapPoint, bool>? includes = null)
    {
        // Walk the model, not scene nodes: other previews may not be ready yet.
        // Compare this row across branches, optionally restricting it to accessible points.
        var visited = new HashSet<MapPoint>();
        var pending = new Stack<MapPoint>();
        pending.Push(point);
        var maximums = new EncounterCounts();
        while (pending.TryPop(out var candidate))
        {
            if (!visited.Add(candidate))
            {
                continue;
            }

            if (candidate.coord.row == point.coord.row && (includes is null || includes(candidate)))
            {
                maximums = maximums.Maximum(CountMaximumEncountersFrom(candidate, countsByPoint));
            }

            foreach (var parent in candidate.parents)
            {
                pending.Push(parent);
            }
            foreach (var child in candidate.Children)
            {
                pending.Push(child);
            }
        }

        return maximums;
    }

    internal static EncounterCounts CountMaximumEncountersFrom(
        MapPoint point,
        Dictionary<MapPoint, EncounterCounts> countsByPoint)
    {
        if (countsByPoint.TryGetValue(point, out var cachedCounts))
        {
            return cachedCounts;
        }

        var descendantMaximums = new EncounterCounts();
        foreach (var child in point.Children)
        {
            descendantMaximums = descendantMaximums.Maximum(
                CountMaximumEncountersFrom(child, countsByPoint));
        }

        // Every route from this point includes its own encounter exactly once.
        var counts = descendantMaximums.Add(point.PointType);
        countsByPoint[point] = counts;
        return counts;
    }
}

internal readonly record struct EncounterCounts(
    int Unknown = 0,
    int Shop = 0,
    int Treasure = 0,
    int RestSite = 0,
    int Monster = 0,
    int Elite = 0)
{
    public EncounterCounts Maximum(EncounterCounts other)
    {
        return new EncounterCounts(
            Math.Max(Unknown, other.Unknown),
            Math.Max(Shop, other.Shop),
            Math.Max(Treasure, other.Treasure),
            Math.Max(RestSite, other.RestSite),
            Math.Max(Monster, other.Monster),
            Math.Max(Elite, other.Elite));
    }

    public EncounterCounts Add(MapPointType pointType)
    {
        return pointType switch
        {
            MapPointType.Unknown => this with { Unknown = Unknown + 1 },
            MapPointType.Shop => this with { Shop = Shop + 1 },
            MapPointType.Treasure => this with { Treasure = Treasure + 1 },
            MapPointType.RestSite => this with { RestSite = RestSite + 1 },
            MapPointType.Monster => this with { Monster = Monster + 1 },
            MapPointType.Elite => this with { Elite = Elite + 1 },
            _ => this,
        };
    }
}
