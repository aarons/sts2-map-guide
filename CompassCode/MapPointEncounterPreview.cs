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
        var preview = CreatePreview(counts);
        preview.Name = $"CompassEncounterPreview{mapPoint.Point.coord.col}_{mapPoint.Point.coord.row}";
        mapPoint.AddChild(preview);
        var tree = mapPoint.GetTree();

        void PositionPreview()
        {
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
            preview.Visible = true;
            PositionPreview();
        }
        void HidePreview(NClickableControl _) => preview.Visible = false;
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

    private static Control CreatePreview(EncounterCounts counts)
    {
        var preview = new Control
        {
            Size = new Vector2(128f, 240f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
            ZIndex = 20,
        };
        preview.AddChild(new TextureRect
        {
            // Disable the texture's intrinsic minimum BEFORE assigning its size.
            // Otherwise Godot clamps Size to the full-size parchment asset.
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Texture = GD.Load<Texture2D>("res://images/atlases/ui_atlas.sprites/map/map_legend.tres"),
            Size = preview.Size,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });

        var font = GD.Load<Font>("res://themes/kreon_bold_glyph_space_one.tres");
        (string Icon, int Count)[] rows =
        [
            ("unknown", counts.Unknown),
            ("shop", counts.Shop),
            ("chest", counts.Treasure),
            ("rest", counts.RestSite),
            ("monster", counts.Monster),
            ("elite", counts.Elite),
        ];
        for (var i = 0; i < rows.Length; i++)
        {
            var (icon, count) = rows[i];
            var y = 24f + i * 32f;
            preview.AddChild(new TextureRect
            {
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                Texture = GD.Load<Texture2D>(
                    $"res://images/atlases/ui_atlas.sprites/map/icons/map_{icon}.tres"),
                Position = new Vector2(26f, y - 3.5f),
                Size = new Vector2(35f, 35f),
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
            var label = new Label
            {
                Text = count.ToString(),
                Position = new Vector2(54f, y),
                Size = new Vector2(36f, 28f),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            label.AddThemeFontOverride("font", font);
            label.AddThemeFontSizeOverride("font_size", 24);
            label.AddThemeColorOverride("font_color", new Color("294667"));
            label.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.063f));
            label.AddThemeConstantOverride("shadow_offset_x", 1);
            label.AddThemeConstantOverride("shadow_offset_y", 1);
            preview.AddChild(label);
        }

        return preview;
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
