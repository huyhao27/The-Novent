using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Session
{
    /// <summary>
    /// What the menu shows the player for each SessionError.
    /// </summary>
    public static class SessionErrorText
    {
        public static string ToPlayerText(SessionError error, IGameText text = null)
        {
            return error switch
            {
                SessionError.None => string.Empty,
                SessionError.RoomNotFound => "Không tìm thấy phòng",
                SessionError.InvalidAddress => text?.Get("ui.join.unreadable") ?? "Địa chỉ IP hoặc cổng không hợp lệ",
                SessionError.ConnectionFailed => "Không kết nối được tới phòng",
                SessionError.Timeout => "Hết thời gian chờ kết nối",
                SessionError.RoomFull => text?.Get("ui.session.room-full") ?? "Phòng đã đủ người",
                SessionError.VersionMismatch => text?.Get("ui.session.version") ?? "Phiên bản game khác với chủ phòng",
                SessionError.ServiceUnavailable => "Không kết nối được dịch vụ online, kiểm tra mạng",
                SessionError.Disconnected => text?.Get("ui.session.disconnected") ?? "Mất kết nối với chủ phòng",
                _ => "Lỗi kết nối"
            };
        }
    }
}
