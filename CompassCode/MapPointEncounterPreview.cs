using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace Compass.CompassCode;

internal static class MapPointEncounterPreview
{
    private static readonly HashSet<ulong> TrackedPoints = [];

    public static void Initialize(SceneTree sceneTree)
    {
        sceneTree.NodeAdded += OnNodeAdded;
        DiscoverExistingMapPoints(sceneTree.Root);
    }

    private static void OnNodeAdded(Node node)
    {
        if (node is NNormalMapPoint mapPoint)
        {
            Track(mapPoint);
        }
    }

    private static void DiscoverExistingMapPoints(Node node)
    {
        OnNodeAdded(node);
        foreach (var child in node.GetChildren())
        {
            DiscoverExistingMapPoints(child);
        }
    }

    private static void Track(NNormalMapPoint mapPoint)
    {
        var instanceId = mapPoint.GetInstanceId();
        if (!TrackedPoints.Add(instanceId))
        {
            return;
        }

        if (mapPoint.IsNodeReady())
        {
            AddPreview(mapPoint, instanceId);
            return;
        }

        void OnTreeExitingBeforeReady()
        {
            mapPoint.Ready -= OnReady;
            mapPoint.TreeExiting -= OnTreeExitingBeforeReady;
            TrackedPoints.Remove(instanceId);
        }

        void OnReady()
        {
            mapPoint.Ready -= OnReady;
            mapPoint.TreeExiting -= OnTreeExitingBeforeReady;
            AddPreview(mapPoint, instanceId);
        }

        mapPoint.Ready += OnReady;
        mapPoint.TreeExiting += OnTreeExitingBeforeReady;
    }

    private static void AddPreview(NNormalMapPoint mapPoint, ulong instanceId)
    {
        var counts = CountMaximumEncounters(mapPoint.Point, []);
        var preview = new Label
        {
            Name = $"CompassEncounterPreview{mapPoint.Point.coord.col}_{mapPoint.Point.coord.row}",
            Text = FormatCounts(counts),
            Position = new Vector2(42f, -70f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
            ZIndex = 20,
        };
        preview.AddThemeFontSizeOverride("font_size", 18);
        preview.AddThemeColorOverride("font_color", Colors.White);
        preview.AddThemeColorOverride("font_outline_color", Colors.Black);
        preview.AddThemeConstantOverride("outline_size", 6);
        mapPoint.AddChild(preview);

        void ShowPreview(NClickableControl _) => preview.Visible = true;
        void HidePreview(NClickableControl _) => preview.Visible = false;
        void CleanUp()
        {
            mapPoint.Focused -= ShowPreview;
            mapPoint.Unfocused -= HidePreview;
            mapPoint.TreeExiting -= CleanUp;
            TrackedPoints.Remove(instanceId);
        }

        mapPoint.Focused += ShowPreview;
        mapPoint.Unfocused += HidePreview;
        mapPoint.TreeExiting += CleanUp;
    }

    private static EncounterCounts CountMaximumEncounters(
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
                CountMaximumEncounters(child, countsByPoint));
        }

        var counts = descendantMaximums.Add(point.PointType);
        countsByPoint[point] = counts;
        return counts;
    }

    private static string FormatCounts(EncounterCounts counts)
    {
        return $"Unknown  {counts.Unknown}\n" +
               $"Merchant {counts.Shop}\n" +
               $"Treasure {counts.Treasure}\n" +
               $"Rest     {counts.RestSite}\n" +
               $"Enemy    {counts.Monster}\n" +
               $"Elite    {counts.Elite}";
    }

    private readonly record struct EncounterCounts(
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
}
