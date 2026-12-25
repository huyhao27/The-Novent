using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.TradeViews;
using Novent.Gameplay.TradeViews.Dev;
using UnityEditor;
using UnityEngine;

namespace Novent.Editor.Scenes
{
    /// <summary>
    /// Makes Scenes/Port.unity from nothing. The scene only holds roots; the port draws itself from the trade
    /// layout, so rebuilding loses nothing but hand edits of the scene. The look asset is kept.
    /// </summary>
    public static class PortSceneBuilder
    {
        private const string ConfigPath = "Assets/_Project/Configs/Port/PortViewsConfig.asset";

        [MenuItem("Novent/Scenes/Rebuild Port")]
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

            var stage = new GameObject("PortStage").AddComponent<PortStage>();
            PlaySceneParts.SetReference(stage, "_config", PlaySceneParts.LoadOrCreate<PortViewsConfig>(ConfigPath));
            PlaySceneParts.SetShapeShader(stage);
            new GameObject("PortFlow").AddComponent<PortFlow>();
            new GameObject("DevStart").AddComponent<PortDevStart>();

            PlaySceneParts.Save(scene, GameScene.Port.ToString());
            AssetDatabase.SaveAssets();
        }
    }
}
