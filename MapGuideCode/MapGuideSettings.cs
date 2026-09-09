using Godot;

namespace MapGuide.MapGuideCode;

internal static class MapGuideSettings
{
    private const string SettingsPath = "user://map_guide.cfg";
    private static readonly ConfigFile Config = new();

    public static bool ShowZeroes { get; private set; }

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
    }

    public static Error SetShowZeroes(bool value)
    {
        ShowZeroes = value;
        Config.SetValue("guides", "show_zeroes", value);
        var error = Config.Save(SettingsPath);
        if (error != Error.Ok)
            GD.PushWarning($"[{MainFile.ModId}] Could not save settings: {error}");
        return error;
    }
}
