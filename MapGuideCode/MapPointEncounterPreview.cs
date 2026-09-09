using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;

namespace MapGuide.MapGuideCode;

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
        if (node is NMapScreen screen)
        {
            MapGuideSettingsMenu.Track(screen);
        }
        if (node is NMapLegendItem legendItem)
        {
            MapLegendEncounterFilter.Track(legendItem);
        }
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
        var countsByPoint = new Dictionary<MapPoint, EncounterCounts>();
        var counts = CountMaximumEncountersFrom(mapPoint.Point, countsByPoint);
        var rowMaximums = CountRowMaximums(mapPoint.Point, countsByPoint);
        var result = CreatePreview(counts, rowMaximums, MapLegendEncounterFilter.For(mapPoint));
        var (preview, updateRows) = result;
        var focused = false;
        preview.Name = $"MapGuideEncounterPreview{mapPoint.Point.coord.col}_{mapPoint.Point.coord.row}";
        mapPoint.AddChild(preview);
        var tree = mapPoint.GetTree();

        void PositionPreview()
        {
            if (!focused)
            {
                return;
            }

            preview.Visible = updateRows();
            if (!preview.Visible)
            {
                return;
            }

            // Work in map-local UI units, letting Godot apply viewport / display scaling.
            // Recalculate while visible so scrolling and resizing keep the guide on screen.
            var inverse = mapPoint.GetGlobalTransformWithCanvas().AffineInverse();
            var viewport = mapPoint.GetViewportRect();
            var topLeft = inverse * viewport.Position;
            var bottomRight = inverse * viewport.End;
            const float gap = 96f;
            const float margin = 12f;
            var x = gap;
            if (x + preview.Size.X > bottomRight.X - margin)
            {
                x = -gap - preview.Size.X;
            }

            preview.Position = new Vector2(
                Mathf.Clamp(x, topLeft.X + margin,
                    Mathf.Max(topLeft.X + margin, bottomRight.X - preview.Size.X - margin)),
                Mathf.Clamp(-preview.Size.Y / 2f, topLeft.Y + margin,
                    Mathf.Max(topLeft.Y + margin, bottomRight.Y - preview.Size.Y - margin)));
        }

        void ShowPreview(NClickableControl _)
        {
            focused = true;
            PositionPreview();
        }
        void HidePreview(NClickableControl _)
        {
            focused = false;
            preview.Visible = false;
        }
        void CleanUp()
        {
            tree.ProcessFrame -= PositionPreview;
            mapPoint.Focused -= ShowPreview;
            mapPoint.Unfocused -= HidePreview;
            mapPoint.TreeExiting -= CleanUp;
            TrackedPoints.Remove(instanceId);
        }

        tree.ProcessFrame += PositionPreview;
        mapPoint.Focused += ShowPreview;
        mapPoint.Unfocused += HidePreview;
        mapPoint.TreeExiting += CleanUp;
    }

    private static EncounterCounts CountRowMaximums(
        MapPoint point,
        Dictionary<MapPoint, EncounterCounts> countsByPoint)
    {
        // Walk the model, not scene nodes: other previews may not be ready yet.
        // Include every point in this row, even on a different branch.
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

            if (candidate.coord.row == point.coord.row)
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

    private static EncounterCounts CountMaximumEncountersFrom(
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

    internal static Control CreateIllustration(bool showZeroes)
    {
        var counts = new EncounterCounts(2, 0, 0, 1, 3, 0);
        var (preview, updateRows) = CreatePreview(counts, new EncounterCounts(3, 1, 1, 2, 4, 1),
            new MapLegendEncounterFilter(), showZeroes);
        preview.Visible = updateRows();
        return preview;
    }

    private static (Control Root, Func<bool> UpdateRows) CreatePreview(
        EncounterCounts counts, EncounterCounts rowMaximums, MapLegendEncounterFilter filter,
        bool? showZeroesOverride = null)
    {
        (MapPointType Type, string Icon, int Count, int RowMaximum)[] rows =
        [
            (MapPointType.Unknown, "unknown", counts.Unknown, rowMaximums.Unknown),
            (MapPointType.Shop, "shop", counts.Shop, rowMaximums.Shop),
            (MapPointType.Treasure, "chest", counts.Treasure, rowMaximums.Treasure),
            (MapPointType.RestSite, "rest", counts.RestSite, rowMaximums.RestSite),
            (MapPointType.Monster, "monster", counts.Monster, rowMaximums.Monster),
            (MapPointType.Elite, "elite", counts.Elite, rowMaximums.Elite),
        ];
        const float verticalPadding = 24f;
        const float rowSpacing = 32f;
        var preview = new Control
        {
            Size = new Vector2(128f, verticalPadding * 2f + rows.Length * rowSpacing),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
            ZIndex = 20,
        };
        var background = new TextureRect
        {
            // Disable the texture's intrinsic minimum BEFORE assigning its size.
            // Otherwise Godot clamps Size to the full-size parchment asset.
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Texture = GD.Load<Texture2D>("res://images/atlases/ui_atlas.sprites/map/map_legend.tres"),
            Size = preview.Size,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        preview.AddChild(background);

        var rowControls = new List<(MapPointType Type, int Count, Control Control)>();
        var font = GD.Load<Font>("res://themes/kreon_bold_glyph_space_one.tres");
        for (var i = 0; i < rows.Length; i++)
        {
            var (type, icon, count, rowMaximum) = rows[i];
            var rowControl = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
            preview.AddChild(rowControl);
            rowControls.Add((type, count, rowControl));
            rowControl.AddChild(new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Texture = GD.Load<Texture2D>(
                    $"res://images/atlases/ui_atlas.sprites/map/icons/map_{icon}.tres"),
                Position = new Vector2(26f, -3.5f),
                Size = new Vector2(35f, 35f),
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
            var label = new Label
            {
                Text = count.ToString(),
                Position = new Vector2(54f, 0f),
                Size = new Vector2(36f, 28f),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            label.AddThemeFontOverride("font", font);
            label.AddThemeFontSizeOverride("font_size", 24);
            var isRowMaximum = count > 0 && count == rowMaximum;
            label.AddThemeColorOverride("font_color",
                isRowMaximum ? new Color("FFD36A") : new Color("294667"));
            if (isRowMaximum)
            {
                // Keep gold readable against the light parchment background.
                label.AddThemeColorOverride("font_outline_color", new Color("594019"));
                label.AddThemeConstantOverride("outline_size", 4);
            }
            label.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.063f));
            label.AddThemeConstantOverride("shadow_offset_x", 1);
            label.AddThemeConstantOverride("shadow_offset_y", 1);
            rowControl.AddChild(label);
        }

        var revision = -1;
        var previousShowZeroes = false;
        var visibleRows = 0;
        bool UpdateRows()
        {
            var showZeroes = showZeroesOverride ?? MapGuideSettings.ShowZeroes;
            if (revision == filter.Revision && previousShowZeroes == showZeroes)
                return visibleRows > 0;

            revision = filter.Revision;
            previousShowZeroes = showZeroes;
            visibleRows = 0;
            foreach (var (type, count, control) in rowControls)
            {
                control.Visible = filter.Includes(type) && (showZeroes || count != 0);
                if (!control.Visible)
                    continue;
                control.Position = new Vector2(0f, verticalPadding + visibleRows * rowSpacing);
                visibleRows++;
            }
            preview.Size = new Vector2(128f, verticalPadding * 2f + visibleRows * rowSpacing);
            background.Size = preview.Size;
            return visibleRows > 0;
        }

        return (preview, UpdateRows);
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
