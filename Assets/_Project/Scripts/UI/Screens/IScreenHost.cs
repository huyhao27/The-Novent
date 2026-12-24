using Novent.Gameplay.Shared.Common;

namespace Novent.UI.Screens
{
    /// <summary>What a presenter may ask of the panel it runs in.</summary>
    public interface IScreenHost
    {
        void Close();

        void Open(ScreenId screen);

        void Confirm(ConfirmModel question);

        /// <summary>A short message to this player, for results no game event announces.</summary>
        void Notify(TextRef text);

        /// <summary>Rebuild the screen; for changes no game event announces.</summary>
        void Refresh();
    }
}
