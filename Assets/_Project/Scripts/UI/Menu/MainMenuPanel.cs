using Novent.Core;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Screens;
using UnityEngine;

namespace Novent.UI.Menu
{
    public sealed class MainMenuPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new MainMenuPresenter(
                text, this, Services.Get<IWorldLibrary>(), Services.Get<WorldStarter>(),
                Services.Get<WorldSummaries>().Read, Quit);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
