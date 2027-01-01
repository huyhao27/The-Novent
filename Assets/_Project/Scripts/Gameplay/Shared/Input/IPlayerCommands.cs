using System;

namespace Novent.Gameplay.Shared.Input
{
    /// <summary>The local player's command for the current simulation step. Per machine, never shared.</summary>
    public interface IPlayerCommands
    {
        PlayerCommand Current { get; }

        /// <summary>Cancels buffered gameplay actions on the first simulation step after the shot.</summary>
        void ResetAfterCameraFilm() { }

        /// <summary>Replaces the keyboard and mouse (bots, tests). Null gives control back.</summary>
        void SetOverride(Func<PlayerCommand> source);
    }
}
