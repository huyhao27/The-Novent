using UnityEngine;

namespace Novent.UI.Menu
{
    /// <summary>Full screen or a window. Unity remembers the choice between runs, so it is not in UiSettings.</summary>
    public static class GameWindow
    {
        // A window as large as the screen would hide its own title bar.
        private const float WindowShare = 0.75f;

        public static bool IsFullScreen => Screen.fullScreen;

        public static void SetFullScreen(bool isFullScreen)
        {
            if (isFullScreen == IsFullScreen)
            {
                return;
            }
            var width = Display.main.systemWidth;
            var height = Display.main.systemHeight;
            if (isFullScreen)
            {
                Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(
                    Mathf.RoundToInt(width * WindowShare), Mathf.RoundToInt(height * WindowShare), FullScreenMode.Windowed);
            }
        }
    }
}
