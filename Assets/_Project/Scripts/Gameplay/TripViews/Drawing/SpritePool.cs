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
        private readonly bool _isBright;
        private readonly Stack<ISpriteView> _idle = new();

        /// <param name="isBright">Its pictures keep their full brightness wherever they are.</param>
        public SpritePool(IVisualFactory factory, Transform root, bool isBright)
        {
            _factory = factory;
            _isBright = isBright;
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
            var view = _factory.CreateSprite(_root);
            return _isBright ? new BrightSprite(view) : view;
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
