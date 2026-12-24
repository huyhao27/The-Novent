using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.StationViews;
using Novent.Gameplay.StationViews.Dev;
using UnityEditor;
using UnityEngine;

namespace Novent.Editor.Scenes
{
    /// <summary>
    /// Makes Scenes/Station.unity from nothing. The scene only holds roots; the station draws itself from
    /// its layout asset, so rebuilding loses nothing but hand edits of the scene. Layout and look are kept.
    /// </summary>
    public static class StationSceneBuilder
    {
        private const string LayoutPath = "Assets/_Project/Configs/Station/StationLayout.asset";
        private const string ConfigPath = "Assets/_Project/Configs/Station/StationViewsConfig.asset";

        [MenuItem("Novent/Scenes/Rebuild Station")]
        private static void RebuildFromMenu()
        {
            if (PlaySceneParts.ConfirmReplaceOpenScenes())
            {
                Rebuild();
            }
        }

        /// <summary>For scripts and batch mode: discards unsaved changes of the open scenes.</summary>
        public static void Rebuild()
        {
            var scene = PlaySceneParts.NewScene();
            PlaySceneParts.AddCamera();
            PlaySceneParts.AddLight();
            PlaySceneParts.AddInput(InputContext.Walk);
            PlaySceneParts.AddUi();

            var stage = new GameObject("StationStage").AddComponent<StationStage>();
            PlaySceneParts.SetReference(stage, "_layout", PlaySceneParts.LoadOrCreate<StationLayout>(LayoutPath));
            PlaySceneParts.SetReference(stage, "_config", PlaySceneParts.LoadOrCreate<StationViewsConfig>(ConfigPath));
            new GameObject("StationFlow").AddComponent<StationFlow>();
            new GameObject("DevStart").AddComponent<StationDevStart>();

            PlaySceneParts.Save(scene, GameScene.Station.ToString());
            AssetDatabase.SaveAssets();
        }
    }
}
