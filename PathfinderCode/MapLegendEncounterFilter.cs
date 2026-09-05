using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace Pathfinder.PathfinderCode;

internal sealed class MapLegendEncounterFilter
{
    private static readonly Dictionary<NMapScreen, MapLegendEncounterFilter> Filters = [];
    private static readonly HashSet<ulong> TrackedItems = [];
    private readonly HashSet<MapPointType> _selected = [];

    public int Revision { get; private set; }

    public bool Includes(MapPointType type) => _selected.Count == 0 || _selected.Contains(type);

    private bool ToggleSelection(MapPointType type)
    {
        if (!_selected.Add(type))
            _selected.Remove(type);
        Revision++;
        return _selected.Contains(type);
    }

    public static MapLegendEncounterFilter For(Node node)
    {
        for (Node? ancestor = node; ancestor is not null; ancestor = ancestor.GetParent())
        {
            if (ancestor is not NMapScreen screen)
                continue;

            if (!Filters.TryGetValue(screen, out var filter))
            {
                filter = new MapLegendEncounterFilter();
                Filters.Add(screen, filter);
                void CleanUp()
                {
                    screen.TreeExiting -= CleanUp;
                    Filters.Remove(screen);
                }
                screen.TreeExiting += CleanUp;
            }
            return filter;
        }

        // A standalone map point has no legend to filter it.
        return new MapLegendEncounterFilter();
    }

    public static void Track(NMapLegendItem item)
    {
        var id = item.GetInstanceId();
        if (!TrackedItems.Add(id))
            return;

        MapLegendEncounterFilter? filter = null;
        MapPointType type = MapPointType.Unassigned;
        Label? marker = null;

        void Toggle(NClickableControl _)
        {
            marker!.Visible = filter!.ToggleSelection(type);
        }

        void OnReady()
        {
            item.Ready -= OnReady;
            // These are the same node names used by NMapLegendItem.SetMapPointType.
            type = item.Name.ToString() switch
            {
                "UnknownLegendItem" => MapPointType.Unknown,
                "MerchantLegendItem" => MapPointType.Shop,
                "TreasureLegendItem" => MapPointType.Treasure,
                "RestSiteLegendItem" => MapPointType.RestSite,
                "EnemyLegendItem" => MapPointType.Monster,
                "EliteLegendItem" => MapPointType.Elite,
                _ => MapPointType.Unassigned,
            };
            if (type == MapPointType.Unassigned)
                return;

            filter = For(item);
            marker = new Label
            {
                Name = "PathfinderSelected",
                Text = "•",
                Position = new Vector2(-18f, 0f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
                Visible = filter._selected.Contains(type),
            };
            marker.AddThemeFontOverride("font", GD.Load<Font>("res://themes/kreon_bold_glyph_space_one.tres"));
            marker.AddThemeFontSizeOverride("font_size", 28);
            marker.AddThemeColorOverride("font_color", new Color("294667"));
            item.AddChild(marker);
            item.Released += Toggle;
        }

        void CleanUp()
        {
            item.Ready -= OnReady;
            item.Released -= Toggle;
            item.TreeExiting -= CleanUp;
            if (filter is not null && filter._selected.Remove(type))
                filter.Revision++;
            TrackedItems.Remove(id);
        }

        item.TreeExiting += CleanUp;
        if (item.IsNodeReady())
            OnReady();
        else
            item.Ready += OnReady;
    }
}
