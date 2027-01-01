using System.Collections.Generic;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Pictures of a numbered list of things. Only those inside the window hold a picture, so a map with
    /// hundreds of nodes needs a dozen of them.
    /// </summary>
    public sealed class MarkerSet
    {
        private const float RingWidth = 0.05f;

        private readonly TripViewKit _kit;
        private readonly SpritePool _pool;
        private readonly List<ISpriteView> _views = new();

        /// <param name="pool">Where the pictures come from; by default things that keep their full brightness.</param>
        public MarkerSet(TripViewKit kit, SpritePool pool = null)
        {
            _kit = kit;
            _pool = pool ?? kit.Sprites;
        }

        /// <summary>Call before drawing when the list may have changed length.</summary>
        public void Resize(int count)
        {
            for (var i = _views.Count - 1; i >= count; i--)
            {
                Hide(i);
                _views.RemoveAt(i);
            }
            while (_views.Count < count)
            {
                _views.Add(null);
            }
        }

        /// <summary>Returns false when the thing is off screen and was not drawn.</summary>
        public bool Draw(int index, in Marker marker, in ViewWindow window)
        {
            if (!window.Contains(marker.Position, marker.Height, 0f))
            {
                Hide(index);
                return false;
            }
            var view = _views[index];
            if (view == null)
            {
                _views[index] = view = _pool.Rent();
                view.SetFallbackSize(marker.BoxSize, marker.BoxHeight);
            }
            view.SetFlip(marker.IsFlipped);
            view.Show(marker.ArtId, marker.State);
            view.SetScale(marker.Scale);
            view.SetTilt(marker.Tilt);
            view.SetTint(marker.Tint);
            view.SetPosition(marker.Position, marker.Height);
            if (marker.RingRadius > 0f)
            {
                _kit.Shapes.AddGroundRing(marker.Position, marker.RingRadius, RingWidth, marker.RingColor);
            }
            return true;
        }

        public ISpriteView ViewAt(int index) => _views[index];

        public void Hide(int index)
        {
            if (_views[index] != null)
            {
                _pool.Return(_views[index]);
                _views[index] = null;
            }
        }

        public void Clear()
        {
            Resize(0);
        }
    }
}
