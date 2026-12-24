using System.Collections.Generic;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// Reuses the pictures of things that come into and leave the screen all the time. They are children
    /// of the trip's root and go down with it.
    /// </summary>
    public sealed class SpritePool
    {
        private readonly IVisualFactory _factory;
        private readonly Transform _root;
        private readonly Stack<ISpriteView> _idle = new();

        public SpritePool(IVisualFactory factory, Transform root)
        {
            _factory = factory;
            _root = root;
        }

        public ISpriteView Rent()
        {
            if (_idle.Count > 0)
            {
                var idle = _idle.Pop();
                idle.SetVisible(true);
                return idle;
            }
            return _factory.CreateSprite(_root);
        }

        public void Return(ISpriteView view)
        {
            view.SetVisible(false);
            view.SetTint(Color.white);
            view.SetScale(1f);
            view.SetTilt(0f);
            view.SetFlip(false);
            _idle.Push(view);
        }
    }
}
