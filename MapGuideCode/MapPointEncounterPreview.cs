using System;
using static MapGuide.MapGuideCode.MapEncounterAnalysis;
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
        if (node is NMapPoint point)
            MapAccessibility.Track(point);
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
        var accessibility = MapAccessibility.For(mapPoint);
        var accessibleMaximums = new EncounterCounts();
        var accessibilityRevision = -1;
        EncounterCounts CurrentMaximums()
        {
            if (!MapGuideSettings.AccessiblePathsOnly || accessibility is null)
                return rowMaximums;
            accessibility.Refresh();
            if (accessibilityRevision != accessibility.Revision)
            {
                accessibilityRevision = accessibility.Revision;
                accessibleMaximums = CountRowMaximums(mapPoint.Point, countsByPoint, accessibility.Includes);
            }
            // Unreachable and already visited nodes must never be highlighted.
            return accessibility.Includes(mapPoint.Point) ? accessibleMaximums : new EncounterCounts();
        }
        var result = CreatePreview(counts, rowMaximums,
            maximumsProvider: CurrentMaximums);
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

    internal static Control CreateIllustration(bool showZeroes, out Action refresh)
    {
        var counts = new EncounterCounts(2, 0, 0, 1, 3, 0);
        var (preview, updateRows) = CreatePreview(counts, new EncounterCounts(3, 0, 0, 1, 3, 0),
            showZeroes, encounterMaskOverride: MapEncounterFilter.All);
        refresh = () => preview.Visible = updateRows();
        refresh();
        return preview;
    }

    internal static Control CreateFilterIllustration(out Action refresh)
    {
        // Every type has a positive count so each checkbox has visible feedback,
        // regardless of the independent zero-count preference.
        var (preview, updateRows) = CreatePreview(new EncounterCounts(2, 1, 1, 2, 3, 1),
            new EncounterCounts(3, 1, 1, 2, 4, 2), false);
        refresh = () => preview.Visible = updateRows();
        refresh();
        return preview;
    }

    internal static void StyleCount(Label label, bool isMaximum)
    {
        var highlighted = isMaximum && MapGuideSettings.HighlightEnabled;
        label.AddThemeColorOverride("font_color", highlighted
            ? MapGuideSettings.HighlightColor : MapGuideSettings.NormalCountColor);
        label.AddThemeColorOverride("font_outline_color", MapGuideSettings.HighlightOutline);
        label.AddThemeConstantOverride("outline_size", highlighted ? 4 : 0);
    }

    private static (Control Root, Func<bool> UpdateRows) CreatePreview(
        EncounterCounts counts, EncounterCounts rowMaximums,
        bool? showZeroesOverride = null, Func<EncounterCounts>? maximumsProvider = null,
        int? encounterMaskOverride = null)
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
        var labels = new List<Label>();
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
            StyleCount(label, count > 0 && count == rowMaximum);
            label.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.063f));
            label.AddThemeConstantOverride("shadow_offset_x", 1);
            label.AddThemeConstantOverride("shadow_offset_y", 1);
            rowControl.AddChild(label);
            labels.Add(label);
        }

        var previousMaximums = rowMaximums;
        var previousHighlightPosition = MapGuideSettings.HighlightPosition;
        var previousHighlightEnabled = MapGuideSettings.HighlightEnabled;
        var previousEncounterMask = -1;
        var previousShowZeroes = false;
        var visibleRows = 0;
        bool UpdateRows()
        {
            var maximums = maximumsProvider?.Invoke() ?? rowMaximums;
            if (maximums != previousMaximums || previousHighlightPosition != MapGuideSettings.HighlightPosition
                || previousHighlightEnabled != MapGuideSettings.HighlightEnabled)
            {
                previousMaximums = maximums;
                previousHighlightPosition = MapGuideSettings.HighlightPosition;
                previousHighlightEnabled = MapGuideSettings.HighlightEnabled;
                int[] values = [maximums.Unknown, maximums.Shop, maximums.Treasure,
                    maximums.RestSite, maximums.Monster, maximums.Elite];
                for (var i = 0; i < labels.Count; i++)
                {
                    StyleCount(labels[i], rows[i].Count > 0 && rows[i].Count == values[i]);
                }
            }
            var showZeroes = showZeroesOverride ?? MapGuideSettings.ShowZeroes;
            var encounterMask = encounterMaskOverride ?? MapGuideSettings.EncounterMask;
            if (previousEncounterMask == encounterMask && previousShowZeroes == showZeroes)
                return visibleRows > 0;

            previousEncounterMask = encounterMask;
            previousShowZeroes = showZeroes;
            visibleRows = 0;
            foreach (var (type, count, control) in rowControls)
            {
                control.Visible = MapEncounterFilter.Includes(encounterMask, type) && (showZeroes || count != 0);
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
}
