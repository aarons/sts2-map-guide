namespace MapGuide.MapGuideCode;

internal static class MapRouteAnalysis
{
    // Legal next destinations plus connected routes beyond them. Limited-use
    // movement effects are not assumed to be reusable on every future floor.
    public static HashSet<T> Descendants<T>(IEnumerable<T> starts, Func<T, IEnumerable<T>> children)
        where T : notnull
    {
        var result = new HashSet<T>();
        var pending = new Stack<T>(starts);
        while (pending.TryPop(out var point))
        {
            if (!result.Add(point))
                continue;
            foreach (var child in children(point))
                pending.Push(child);
        }
        return result;
    }
}
