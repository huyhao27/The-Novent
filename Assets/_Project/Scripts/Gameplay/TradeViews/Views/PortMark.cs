using System;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>A mark painted on the floor of the port (web 164, render/cang.mjs ngam).</summary>
    public sealed class PortMark : IDisposable
    {
        private const float PixelsPerUnit = 216f;

        private readonly Sprite _sprite;
        private readonly FlatPicture _picture;

        public PortMark(string id, IVisualCatalog catalog, Transform parent)
        {
            if (catalog.TryGet(id, VisualStates.Default, out var entry) && entry.Sprite != null)
            {
                _sprite = entry.Sprite;
                _picture = new FlatPicture(id, parent, PictureShader.Get(), false, DrawOrder.Standing - 30);
            }
        }

        /// <summary>The slow breathing of the marks, as a size factor.</summary>
        public static float Pulse(float time, bool isCalm)
        {
            return isCalm ? 1f : 1.02f + 0.02f * Mathf.Sin(time * 8f);
        }

        /// <summary>False without the picture, so the caller draws lines.</summary>
        public bool Draw(bool isShown, Vector2 at, float pulse)
        {
            if (_picture == null)
            {
                return false;
            }
            if (isShown)
            {
                _picture.ShowAlong(_sprite, at, Vector2.right, PixelsPerUnit / pulse);
            }
            else
            {
                _picture.Hide();
            }
            return isShown;
        }

        public void Dispose()
        {
            _picture?.Dispose();
        }
    }
}
