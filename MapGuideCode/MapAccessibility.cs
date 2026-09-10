using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace MapGuide.MapGuideCode;

// Read the map's own travel decisions, including ShouldAllowFreeTravel hooks and
// special start/boss handling. Never invoke gameplay hooks with hypothetical state.
internal sealed class MapAccessibility
{
    private static readonly Dictionary<NMapScreen, MapAccessibility> Screens = [];
    private readonly HashSet<NMapPoint> _nodes = [];
    private HashSet<MapPoint> _destinations = [];
    private HashSet<MapPoint> _accessible = [];
    public int Revision { get; private set; }

    public static MapAccessibility? For(Node node)
    {
        for (Node? ancestor = node; ancestor is not null; ancestor = ancestor.GetParent())
        {
            if (ancestor is not NMapScreen screen)
                continue;
            if (!Screens.TryGetValue(screen, out var accessibility))
            {
                accessibility = new MapAccessibility();
                Screens.Add(screen, accessibility);
                screen.TreeExiting += () => Screens.Remove(screen);
            }
            return accessibility;
        }
        return null;
    }

    public static void Track(NMapPoint node)
    {
        void Attach()
        {
            var accessibility = For(node);
            if (accessibility is null || !accessibility._nodes.Add(node))
                return;
            node.TreeExiting += () => accessibility._nodes.Remove(node);
        }
        if (node.IsNodeReady())
            Attach();
        else
            node.Ready += Attach;
    }

    public void Refresh()
    {
        var destinations = _nodes.Where(node => node.State == MapPointState.Travelable)
            .Select(node => node.Point).ToHashSet();
        if (_destinations.SetEquals(destinations))
            return;
        _destinations = destinations;
        _accessible = MapRouteAnalysis.Descendants(destinations, point => point.Children);
        Revision++;
    }

    public bool Includes(MapPoint point) => _accessible.Contains(point);
}
