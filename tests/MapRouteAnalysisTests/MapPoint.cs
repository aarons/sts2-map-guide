// Minimal map model for exercising production analysis without the Godot runtime.
namespace MegaCrit.Sts2.Core.Map;
internal enum MapPointType { Unassigned, Unknown, Shop, Treasure, RestSite, Monster, Elite }
internal sealed class MapPoint(int row, MapPointType type)
{
    public readonly (int col, int row) coord = (0, row);
    public MapPointType PointType { get; } = type;
    public List<MapPoint> Children { get; } = [];
    public List<MapPoint> parents { get; } = [];
    public MapPoint Connect(MapPoint child)
    {
        Children.Add(child);
        child.parents.Add(this);
        return child;
    }
}
