using Novent.Core.Session;

namespace Novent.Gameplay.Shared.Session
{
    /// <summary>
    /// What the menu shows the player for each SessionError. Kept beside the contract so every
    /// screen words a failure the same way; moves to the localization table when that exists.
    /// </summary>
    public static class SessionErrorText
    {
        public static string ToPlayerText(SessionError error)
        {
            return error switch
            {
                SessionError.None => string.Empty,
                SessionError.RoomNotFound => "Không tìm thấy phòng",
                SessionError.InvalidAddress => "Địa chỉ IP hoặc cổng không hợp lệ",
                SessionError.ConnectionFailed => "Không kết nối được tới phòng",
                SessionError.Timeout => "Hết thời gian chờ kết nối",
                SessionError.RoomFull => "Phòng đã đủ người",
                SessionError.VersionMismatch => "Phiên bản game khác với chủ phòng",
                SessionError.ServiceUnavailable => "Không kết nối được dịch vụ online, kiểm tra mạng",
                SessionError.Disconnected => "Mất kết nối với chủ phòng",
                _ => "Lỗi kết nối"
            };
        }
    }
}
