using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.TripViews;
using Novent.Gameplay.TripViews.Dev;
using UnityEditor;
using UnityEngine;

namespace Novent.Editor.Scenes
{
    /// <summary>
    /// Makes Scenes/Expedition.unity from nothing. The scene only holds roots; the trip draws itself, so
    /// rebuilding loses nothing but hand edits of the scene. Prefabs and configs are kept.
    /// </summary>
    public static class TripSceneBuilder
    {
        private const string ConfigPath = "Assets/_Project/Configs/Trip/TripViewConfig.asset";
        private const string ShapeShader = "Novent/Shape Decal";

        [MenuItem("Novent/Scenes/Rebuild Expedition")]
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
            var shader = Shader.Find(ShapeShader);
            if (shader == null)
            {
                throw new MissingReferenceException($"Shader {ShapeShader} is missing or does not compile.");
            }

            var scene = PlaySceneParts.NewScene();
            PlaySceneParts.AddCamera();
            PlaySceneParts.AddLight();
            PlaySceneParts.AddInput(InputContext.Flight);
            PlaySceneParts.AddUi();

            var stage = new GameObject("TripStage").AddComponent<TripStage>();
            PlaySceneParts.SetReference(stage, "_config", PlaySceneParts.LoadOrCreate<TripViewConfig>(ConfigPath));
            PlaySceneParts.SetReference(stage, "_shapeShader", shader);
            new GameObject("DevStart").AddComponent<TripDevStart>();

            PlaySceneParts.Save(scene, GameScene.Expedition.ToString());
            AssetDatabase.SaveAssets();
        }
    }
}
