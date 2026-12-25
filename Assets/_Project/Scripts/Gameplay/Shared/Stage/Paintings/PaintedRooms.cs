using System.Collections.Generic;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// Rooms painted side by side. Walls between two rooms exist twice, and rooms behind a closed door are not
    /// known yet.
    /// </summary>
    public sealed class PaintedRooms
    {
        private readonly HashSet<string> _closed = new();
        private readonly HashSet<string> _hidden = new();

        /// <summary>The room one stands in.</summary>
        public string Here { get; set; }

        public void Reset()
        {
            _closed.Clear();
            _hidden.Clear();
        }

        /// <param name="roomsBehind">Not seen while the door is closed.</param>
        public void Close(string doorId, IReadOnlyList<string> roomsBehind)
        {
            _closed.Add(doorId);
            for (var i = 0; i < roomsBehind.Count; i++)
            {
                _hidden.Add(roomsBehind[i]);
            }
        }

        public bool IsHidden(string room)
        {
            return _hidden.Contains(room);
        }

        public bool IsShown(string room, PaintedPiece piece)
        {
            return IsPlaceShown(room, piece) && (string.IsNullOrEmpty(piece.DoorId) || _closed.Contains(piece.DoorId));
        }

        /// <summary>As if the piece's door were closed: for a door on the move.</summary>
        public bool IsPlaceShown(string room, PaintedPiece piece)
        {
            if (_hidden.Contains(room))
            {
                return false;
            }

            switch (piece.Show)
            {
                case PaintedShow.Own:
                    return room == Here || _hidden.Contains(piece.SharedWith);
                case PaintedShow.Shared:
                    return piece.SharedWith != Here;
                default:
                    return true;
            }
        }
    }
}
