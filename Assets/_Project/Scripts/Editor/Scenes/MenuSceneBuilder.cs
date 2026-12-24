using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Input;
using UnityEditor;

namespace Novent.Editor.Scenes
{
    /// <summary>Makes Scenes/MainMenu.unity from nothing. UiFlow opens the menu itself once the scene has a UI root.</summary>
    public static class MenuSceneBuilder
    {
        [MenuItem("Novent/Scenes/Rebuild Main Menu")]
        private static void RebuildFromMenu()
        {
            if (PlaySceneParts.ConfirmReplaceOpenScenes())
            {
                Rebuild();
            }
        }

        [MenuItem("Novent/Scenes/Rebuild All", priority = 100)]
        private static void RebuildAllFromMenu()
        {
            if (PlaySceneParts.ConfirmReplaceOpenScenes())
            {
                RebuildAll();
            }
        }

        /// <summary>For scripts and batch mode: discards unsaved changes of the open scenes.</summary>
        public static void Rebuild()
        {
            var scene = PlaySceneParts.NewScene();
            PlaySceneParts.AddCamera();
            PlaySceneParts.AddLight();
            PlaySceneParts.AddInput(InputContext.UI);
            PlaySceneParts.AddUi();
            PlaySceneParts.Save(scene, GameScene.MainMenu.ToString());
        }

        /// <summary>Every play scene; the menu last, so it is the one left open.</summary>
        public static void RebuildAll()
        {
            TripSceneBuilder.Rebuild();
            StationSceneBuilder.Rebuild();
            PortSceneBuilder.Rebuild();
            Rebuild();
        }
    }
}
