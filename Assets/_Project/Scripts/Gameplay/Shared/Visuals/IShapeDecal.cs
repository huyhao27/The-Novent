using UnityEngine;

namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>A flat shape on the play plane: attack warnings, ranges, rings.</summary>
    public interface IShapeDecal
    {
        void ShowDisc(Vector2 center, float radius, Color color);

        void ShowRing(Vector2 center, float radius, float width, Color color);

        void ShowStrip(Vector2 from, Vector2 to, float width, Color color);

        void ShowCone(Vector2 origin, Vector2 direction, float radius, float angleDegrees, Color color);

        void Hide();

        /// <summary>Destroys the decal.</summary>
        void Release();
    }
}
