using Novent.Core;
using Novent.Core.Session;

namespace Novent.UI.Flow
{
    /// <summary>
    /// Leaving the window pauses a solo game. A session others can join goes on, even while nobody has
    /// joined yet: its host may be reading the room code to a friend.
    /// </summary>
    public static class FocusPause
    {
        public static bool ShouldPause(bool isInWorld, bool isPanelOpen, SessionMode mode, int playerCount)
        {
            return isInWorld && !isPanelOpen && playerCount <= 1 && mode is not (SessionMode.Direct or SessionMode.Relay);
        }

        /// <summary>The same with the session as it is now; scenes started on their own have none and count as solo.</summary>
        public static bool ShouldPause(bool isInWorld, bool isPanelOpen)
        {
            var mode = Services.TryGet(out ISessionLauncher launcher) ? launcher.Status.Mode : SessionMode.None;
            var playerCount = Services.TryGet(out INetSession session) ? session.Players.Count : 1;
            return ShouldPause(isInWorld, isPanelOpen, mode, playerCount);
        }
    }
}
