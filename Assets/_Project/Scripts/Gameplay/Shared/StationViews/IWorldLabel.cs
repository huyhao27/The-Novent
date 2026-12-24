using UnityEngine;

namespace Novent.Gameplay.Shared.StationViews
{
    /// <summary>A line or two of text in the world, centred on its point. Setting the same value again is free.</summary>
    public interface IWorldLabel
    {
        void SetText(string text);

        void SetColor(Color color);

        void SetPosition(Vector2 plane, float height);

        void SetVisible(bool isVisible);

        /// <summary>Destroys the label.</summary>
        void Release();
    }
}
