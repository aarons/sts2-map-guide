using Godot;

namespace MapGuide.MapGuideCode;

// A fixed example, independent of the run, encounter filters, and map input.
internal sealed class MapComparisonIllustration
{
    private static readonly string MapArt = ResourceLoader.Exists("res://images/atlases/compressed_atlas.sprites/map_dot.tres")
        ? "res://images/atlases/compressed_atlas.sprites/"
        : "res://images/atlases/compressed.sprites/map/";
    private const string Icons = "res://images/atlases/ui_atlas.sprites/map/icons/";
    private readonly Control _comparison;
    private readonly Control _unreachableCount;
    private readonly Label _two;
    private readonly Label _three;
    private readonly Label _compared;
    private readonly Label _here;
    private readonly Label _reachable;
    private readonly Label _unreachable;
    private string _excludedText = "", _includedText = "";
    private bool? _accessible;
    private Tween? _transition;

    public Control Root { get; } = new()
    {
        Name = "ComparisonExample",
        CustomMinimumSize = new Vector2(636, 284),
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    public MapComparisonIllustration()
    {
        Texture(Root, "res://images/packed/map/map_bgs/overgrowth/map_middle_overgrowth.png",
            Vector2.Zero, new Vector2(636, 284)).StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
        // Keep the native map's dotted paths and circled visited node. The right
        // branch remains unreachable even when its count joins the comparison.
        var ink = new Color("574D57");
        var faded = new Color(ink, 0.3f);
        var current = new Vector2(210, 218);
        var missed = new Vector2(518, 218);
        var past = new Vector2(332, 268);
        Vector2[] destinations = [new(112, 78), new(308, 78), new(518, 78)];
        Path(past, current, ink);
        Path(past, missed, faded);
        Path(current, destinations[0], ink);
        Path(current, destinations[1], ink);
        Path(missed, destinations[2], faded);
        for (var i = 0; i < destinations.Length; i++)
        {
            Path(destinations[i], destinations[i] + new Vector2(i == 1 ? 12 : -8, -36),
                i == 2 ? faded : ink, inset: 14);
            Icon(destinations[i], "unknown", i == 2 ? 0.3f : 1f);
        }
        Icon(current, "monster");
        Icon(missed, "unknown", 0.3f);
        Icon(past, "rest", 0.5f, 28);
        Texture(Root, MapArt + "map_circle_4.tres", current - new Vector2(37, 36),
            new Vector2(74, 72)).Modulate = ink;

        Count(112, "1", out var one);
        Count(308, "2", out _two);
        _unreachableCount = Count(518, "3", out _three);
        MapPointEncounterPreview.StyleCount(one, false);

        _comparison = new Control
        {
            Position = new Vector2(60, 32), Size = new Vector2(304, 10),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        Root.AddChild(_comparison);
        _comparison.Draw += () =>
        {
            var color = new Color("574D57");
            _comparison.DrawPolyline([new(0, 10), Vector2.Zero,
                new(_comparison.Size.X, 0), new(_comparison.Size.X, 10)], color, 2, true);
        };
        _comparison.Resized += _comparison.QueueRedraw;
        _compared = Caption(24, 0, 588);
        _reachable = Caption(52, 158, 316);
        _unreachable = Caption(422, 158, 192);
        _here = Caption(122, 245, 176);
        Root.VisibilityChanged += () =>
        {
            // Reopening always shows the selected state, never a half-finished transition.
            if (!Root.IsVisibleInTree())
                Settle();
        };
        Root.TreeExiting += () => _transition?.Kill();
        Refresh();
    }

    public void Localize(string compared, string here, string reachable, string excluded, string included)
    {
        _compared.Text = compared;
        _here.Text = here;
        _reachable.Text = reachable;
        _excludedText = excluded;
        _includedText = included;
        Refresh();
    }

    public void Refresh(bool animate = false)
    {
        var accessible = MapGuideSettings.AccessiblePathsOnly;
        MapPointEncounterPreview.StyleCount(_two, accessible);
        MapPointEncounterPreview.StyleCount(_three, !accessible);
        _unreachable.Text = accessible ? _excludedText : _includedText;
        if (_accessible == accessible)
            return;
        _accessible = accessible;
        _transition?.Kill();
        if (!animate || !Root.IsInsideTree() || !Root.IsVisibleInTree())
        {
            Settle();
            return;
        }
        _transition = Root.CreateTween().SetParallel()
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _transition.TweenProperty(_comparison, "size:x", accessible ? 304f : 514f, 0.22);
        _transition.TweenProperty(_unreachableCount, "modulate:a", accessible ? 0.35f : 1f, 0.22);
    }

    private void Settle()
    {
        _transition?.Kill();
        _transition = null;
        var accessible = MapGuideSettings.AccessiblePathsOnly;
        _comparison.Size = new Vector2(accessible ? 304 : 514, 10);
        _unreachableCount.Modulate = new Color(1, 1, 1, accessible ? 0.35f : 1f);
    }

    private void Path(Vector2 from, Vector2 to, Color color, float inset = 22)
    {
        var direction = (to - from).Normalized();
        var distance = from.DistanceTo(to);
        for (var step = inset; step < distance - inset; step += 13)
        {
            var dot = Texture(Root, MapArt + "map_dot.tres",
                from + direction * step - new Vector2(5, 5), new Vector2(10, 10));
            dot.PivotOffset = new Vector2(5, 5);
            dot.Rotation = direction.Angle() + Mathf.Pi / 2;
            dot.Modulate = color;
        }
    }

    private void Icon(Vector2 center, string name, float opacity = 1, float size = 56)
    {
        Texture(Root, Icons + $"map_{name}.tres", center - Vector2.One * size / 2,
            Vector2.One * size).Modulate = new Color(1, 1, 1, opacity);
    }

    private Control Count(float x, string count, out Label label)
    {
        var tile = new Control
        {
            Position = new Vector2(x - 48, 104), Size = new Vector2(96, 48),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        Root.AddChild(tile);
        Texture(tile, "res://images/atlases/ui_atlas.sprites/map/map_legend.tres",
            Vector2.Zero, tile.Size, stretch: false);
        Texture(tile, Icons + "map_elite.tres", new Vector2(12, 8), new Vector2(32, 32));
        label = new Label { Text = count, Position = new Vector2(49, 2), MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", 30);
        tile.AddChild(label);
        return tile;
    }

    private Label Caption(float x, float y, float width)
    {
        var label = new Label
        {
            Position = new Vector2(x, y), Size = new Vector2(width, 26),
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        label.AddThemeFontSizeOverride("font_size", 18);
        label.AddThemeColorOverride("font_color", new Color("34303A"));
        // Keep small annotations readable where dotted connections pass beneath.
        label.AddThemeColorOverride("font_outline_color", new Color("BCA683"));
        label.AddThemeConstantOverride("outline_size", 2);
        Root.AddChild(label);
        return label;
    }

    private static TextureRect Texture(Control parent, string path, Vector2 position, Vector2 size, bool stretch = true)
    {
        var texture = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Texture = GD.Load<Texture2D>(path), Position = position, Size = size,
            StretchMode = stretch ? TextureRect.StretchModeEnum.KeepAspectCentered : TextureRect.StretchModeEnum.Scale,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        parent.AddChild(texture);
        return texture;
    }
}
