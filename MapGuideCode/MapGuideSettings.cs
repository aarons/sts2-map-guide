using Godot;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Modding;

namespace MapGuide.MapGuideCode;

internal static class MapGuideSettings
{
    private const string SettingsName = "map_guide.cfg";
    private const string LegacyPath = "user://" + SettingsName;
    private static readonly ConfigFile Config = new();
    private static Func<string, string, bool>? _writeText;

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
        var error = LoadConfig();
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

    private static Error LoadConfig()
    {
        // Stable has no ModStorage type. Bind its public API during initialization
        // so the same DLL also loads and builds against the stable game.
        var storageType = typeof(ModInitializerAttribute).Assembly.GetType("MegaCrit.Sts2.Core.Modding.ModStorage");
        if (storageType == null)
            return Config.Load(LegacyPath);

        var store = storageType.GetMethod("For", [typeof(string)])!.Invoke(null, [MainFile.ModId]);
        _writeText = storageType.GetMethod("WriteText")!.CreateDelegate<Func<string, string, bool>>(store);
        var exists = storageType.GetMethod("Exists")!.CreateDelegate<Func<string, bool>>(store);
        if (exists(SettingsName))
        {
            var readText = storageType.GetMethod("ReadText")!.CreateDelegate<Func<string, string?>>(store);
            return readText(SettingsName) is string text ? Config.Parse(text) : Error.FileCantRead;
        }

        var error = Config.Load(LegacyPath);
        if (error == Error.Ok)
            Save(); // Keep the imported settings in memory even if the copy fails.
        return error;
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
        var error = Error.Ok;
        if (_writeText == null)
            error = Config.Save(LegacyPath);
        else if (!_writeText(SettingsName, Config.EncodeToText()))
            error = Error.FileCantWrite;
        if (error != Error.Ok)
            GD.PushWarning($"[{MainFile.ModId}] Could not save settings: {error}");
        return error;
    }
}
