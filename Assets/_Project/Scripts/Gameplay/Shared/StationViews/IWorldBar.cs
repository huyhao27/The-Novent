using UnityEngine;

namespace Novent.Gameplay.Shared.StationViews
{
    /// <summary>A progress bar in the world, centred on its point.</summary>
    public interface IWorldBar
    {
        void SetThreshold(float fraction);

        /// <param name="fraction">0–1.</param>
        void SetValue(float fraction);

        void SetColor(Color color);

        void SetPosition(Vector2 plane, float height);

        void SetVisible(bool isVisible);

        /// <summary>Destroys the bar.</summary>
        void Release();
    }
}
