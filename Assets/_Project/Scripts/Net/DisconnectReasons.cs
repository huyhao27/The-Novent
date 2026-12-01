using Novent.Core.Session;

namespace Novent.Net
{
    /// <summary>
    /// Reason strings the host puts in a rejected connection approval; the client reads them back
    /// from NetworkManager.DisconnectReason to report a SessionError the menu can show.
    /// </summary>
    public static class DisconnectReasons
    {
        public const string Offline = "novent.offline";
        public const string RoomFull = "novent.room_full";
        public const string VersionMismatch = "novent.version";

        public static SessionError ToError(string reason, SessionError fallback)
        {
            return reason switch
            {
                Offline => SessionError.RoomNotFound,
                RoomFull => SessionError.RoomFull,
                VersionMismatch => SessionError.VersionMismatch,
                _ => fallback
            };
        }
    }
}
