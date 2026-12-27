using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Visuals
{
    /// <summary>
    /// Which cell of a player's sheet shows a pose. Every sheet has a column per direction, starting at
    /// the one facing -z and turning towards +x.
    /// </summary>
    public static class SheetFrames
    {
        public const int Directions = 8;
        public const int SpaceRows = 5;
        public const int StationRows = 1 + 2 * StepsPerStride;

        private const int StepsPerStride = 6;

        // Rows of the space suit: drifting, flying and dashing with empty hands, then the first two with a tool.
        private const int DriftRow = 0;
        private const int FlyRow = 1;
        private const int DashRow = 2;
        private const int ToolRows = 3;

        // Rows of the station suit: standing, six of a walk, six of a jog.
        private const int StandRow = 0;
        private const int WalkRow = 1;
        private const int JogRow = WalkRow + StepsPerStride;

        public static int RowsOf(CharacterSuit suit)
        {
            return suit == CharacterSuit.Station ? StationRows : SpaceRows;
        }

        public static int ColumnOf(Vector2 facing)
        {
            var turn = Mathf.Atan2(facing.x, -facing.y) / (2f * Mathf.PI);
            return (Mathf.RoundToInt(turn * Directions) + Directions) % Directions;
        }

        /// <param name="stride">Phase of the walk in double steps.</param>
        public static int RowOf(CharacterSuit suit, CharacterPose pose, bool hasTool, float stride)
        {
            if (suit == CharacterSuit.Station)
            {
                var step = Mathf.FloorToInt(Mathf.Repeat(stride, 1f) * StepsPerStride) % StepsPerStride;
                return pose switch
                {
                    CharacterPose.Walk => WalkRow + step,
                    CharacterPose.Jog => JogRow + step,
                    _ => StandRow
                };
            }

            return pose switch
            {
                CharacterPose.Dash => DashRow,
                CharacterPose.Fly => hasTool ? ToolRows + FlyRow : FlyRow,
                _ => hasTool ? ToolRows + DriftRow : DriftRow
            };
        }
    }
}
