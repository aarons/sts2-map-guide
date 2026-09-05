using Godot;
using MegaCrit.Sts2.Core.Modding;

namespace Pathfinder.PathfinderCode;

[ModInitializer(nameof(Initialize))]
public static class MainFile
{
    public const string ModId = "Pathfinder";

    public static void Initialize()
    {
        if (Engine.GetMainLoop() is not SceneTree sceneTree)
        {
            GD.PushError($"[{ModId}] Could not find the active Godot SceneTree.");
            return;
        }

        MapPointEncounterPreview.Initialize(sceneTree);
    }
}
