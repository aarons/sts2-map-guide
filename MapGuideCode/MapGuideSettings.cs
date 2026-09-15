using Godot;
using MegaCrit.Sts2.Core.Map;

namespace MapGuide.MapGuideCode;

internal static class MapGuideSettings
{
    private const string SettingsPath = "user://map_guide.cfg";
    private static readonly ConfigFile Config = new();

    public const int DefaultHighlightPosition = 43;
    public const int MaximumHighlightPosition = 360;
    public static readonly Color DefaultHighlightColor = new("FFD36A");
    private static readonly Color DefaultHighlightOutline = new("594019");
    public static readonly Color NormalCountColor = new("294667");

    public static int EncounterMask { get; private set; } = MapEncounterFilter.All;

    public static bool ShowZeroes { get; private set; }
    public static bool AccessiblePathsOnly { get; private set; } = true;
    public static int HighlightPosition { get; private set; } = DefaultHighlightPosition;
    public static bool HighlightEnabled { get; private set; } = true;
    public static Color HighlightColor => ColorAtPosition(HighlightPosition);
    public static Color HighlightOutline => RotateHue(DefaultHighlightOutline, HighlightPosition);

    public static void Load()
    {
        var error = Config.Load(SettingsPath);
        if (error == Error.FileNotFound)
            return;
        if (error != Error.Ok)
        {
            GD.PushWarning($"[{MainFile.ModId}] Could not load settings: {error}");
            return;
        }

        var value = Config.GetValue("guides", "encounter_mask", MapEncounterFilter.All);
        if (value.VariantType == Variant.Type.Int
            && value.AsInt64() is >= 0 and <= MapEncounterFilter.All)
            EncounterMask = value.AsInt32();
        value = Config.GetValue("guides", "show_zeroes", false);
        if (value.VariantType == Variant.Type.Bool)
            ShowZeroes = value.AsBool();
        value = Config.GetValue("guides", "accessible_paths_only", true);
        if (value.VariantType == Variant.Type.Bool)
            AccessiblePathsOnly = value.AsBool();
        value = Config.GetValue("guides", "highlight_position", DefaultHighlightPosition);
        if (value.VariantType == Variant.Type.Int
            && value.AsInt64() is >= 0 and <= MaximumHighlightPosition)
            HighlightPosition = value.AsInt32();
        value = Config.GetValue("guides", "highlight_enabled", true);
        if (value.VariantType == Variant.Type.Bool)
            HighlightEnabled = value.AsBool();
    }

    public static Error SetEncounterIncluded(MapPointType type, bool included)
    {
        var bit = MapEncounterFilter.Bit(type);
        return SetEncounterMask(included ? EncounterMask | bit : EncounterMask & ~bit);
    }

    public static Error SetEncounterMask(int mask)
    {
        EncounterMask = mask & MapEncounterFilter.All;
        Config.SetValue("guides", "encounter_mask", EncounterMask);
        return Save();
    }

    public static Error SetShowZeroes(bool value)
    {
        ShowZeroes = value;
        Config.SetValue("guides", "show_zeroes", value);
        return Save();
    }

    public static Error SetAccessiblePathsOnly(bool value)
    {
        AccessiblePathsOnly = value;
        Config.SetValue("guides", "accessible_paths_only", value);
        return Save();
    }

    public static void PreviewHighlight(int position)
    {
        HighlightPosition = Math.Clamp(position, 0, MaximumHighlightPosition);
    }

    public static void PreviewHighlightEnabled(bool enabled)
    {
        HighlightEnabled = enabled;
    }

    public static Error SaveHighlight()
    {
        Config.SetValue("guides", "highlight_position", HighlightPosition);
        Config.SetValue("guides", "highlight_enabled", HighlightEnabled);
        return Save();
    }

    public static Color ColorAtPosition(int position) => RotateHue(DefaultHighlightColor, position);

    private static Color RotateHue(Color color, int position)
    {
        // Avoid HSV round-trip rounding at the default position.
        if (position == DefaultHighlightPosition)
            return color;
        var hue = Mathf.PosMod(color.H + (position - DefaultHighlightPosition) / 360f, 1f);
        return Color.FromHsv(hue, color.S, color.V);
    }

    private static Error Save()
    {
        var error = Config.Save(SettingsPath);
        if (error != Error.Ok)
            GD.PushWarning($"[{MainFile.ModId}] Could not save settings: {error}");
        return error;
    }
}
