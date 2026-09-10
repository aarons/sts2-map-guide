using Godot;

namespace MapGuide.MapGuideCode;

internal static class MapGuideSettings
{
    private const string SettingsPath = "user://map_guide.cfg";
    private static readonly ConfigFile Config = new();

    public static bool ShowZeroes { get; private set; }
    public static bool AccessiblePathsOnly { get; private set; } = true;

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

        var value = Config.GetValue("guides", "show_zeroes", false);
        if (value.VariantType == Variant.Type.Bool)
            ShowZeroes = value.AsBool();
        value = Config.GetValue("guides", "accessible_paths_only", true);
        if (value.VariantType == Variant.Type.Bool)
            AccessiblePathsOnly = value.AsBool();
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

    private static Error Save()
    {
        var error = Config.Save(SettingsPath);
        if (error != Error.Ok)
            GD.PushWarning($"[{MainFile.ModId}] Could not save settings: {error}");
        return error;
    }
}
