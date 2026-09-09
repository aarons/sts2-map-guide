using Godot;
using MegaCrit.Sts2.Core.Modding;

namespace MapGuide.MapGuideCode;

[ModInitializer(nameof(Initialize))]
public static class MainFile
{
    public const string ModId = "MapGuide";

    public static void Initialize()
    {
        if (Engine.GetMainLoop() is not SceneTree sceneTree)
        {
            GD.PushError($"[{ModId}] Could not find the active Godot SceneTree.");
            return;
        }

        MapGuideSettings.Load();
        MapPointEncounterPreview.Initialize(sceneTree);
    }
}
