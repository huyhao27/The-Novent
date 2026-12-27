using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Whether a painted wall or machine hides somebody standing behind it.</summary>
    public static class Cover
    {
        // Chest over the feet, u on screen.
        private const float ChestHeight = 0.556f;

        public static bool Hides(PaintedPlace place, Vector2 person)
        {
            if (place == null)
            {
                return false;
            }

            foreach (var piece in place.Pieces)
            {
                if (piece.Layer == PaintedLayer.Standing && Hides(piece, person))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool Hides(PaintedPiece piece, Vector2 person)
        {
            var chest = IsoView.ToScreen(person) + Vector2.up * ChestHeight;
            var inside = chest - piece.Corner;
            if (inside.x <= 0f || inside.x >= piece.Size.x || inside.y >= 0f || inside.y <= -piece.Size.y ||
                piece.Foot == null || piece.Foot.Length == 0)
            {
                return false;
            }

            // The same upright plane the piece is drawn on.
            PaintedQuad.WallOf(piece.Foot, out var from, out var to);
            var start = IsoView.ToScreen(from).x;
            var share = (chest.x - start) / (IsoView.ToScreen(to).x - start);
            return Vector2.Dot(from + (to - from) * share - person, IsoView.PlaneAway) < 0f;
        }
    }
}
