using Novent.Gameplay.Shared.Common;

namespace Novent.Gameplay.Shared.Story
{
    /// <summary>One line of advice and the room it points to.</summary>
    public readonly struct StationHint
    {
        public StationHint(TextRef text, string roomId)
        {
            Text = text;
            RoomId = roomId;
        }

        public TextRef Text { get; }

        /// <summary>A StationRooms or GameIds room id; null = nowhere.</summary>
        public string RoomId { get; }
    }
}
