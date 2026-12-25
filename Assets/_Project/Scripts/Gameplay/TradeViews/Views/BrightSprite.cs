using System.Collections.Generic;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>A picture drawn after the light sheet. It lifts its renderers again whenever its art may have changed.</summary>
    public sealed class BrightSprite : ISpriteView
    {
        private static readonly List<Renderer> s_renderers = new();

        private readonly ISpriteView _view;
        private string _id;
        private string _state;

        public BrightSprite(ISpriteView view)
        {
            _view = view;
        }

        public Transform Root => _view.Root;

        public static void Lift(Transform root)
        {
            root.GetComponentsInChildren(true, s_renderers);
            foreach (var renderer in s_renderers)
            {
                renderer.sortingOrder = DrawOrder.Actors;
            }
        }

        public void Show(string id, string state)
        {
            _view.Show(id, state);
            if (_id != id || _state != state)
            {
                _id = id;
                _state = state;
                Lift(Root);
            }
        }

        public void SetPosition(Vector2 plane, float height = 0f)
        {
            _view.SetPosition(plane, height);
        }

        public void SetFlip(bool isFlipped)
        {
            _view.SetFlip(isFlipped);
        }

        public void SetScale(float scale)
        {
            _view.SetScale(scale);
        }

        public void SetTilt(float degrees)
        {
            _view.SetTilt(degrees);
        }

        public void SetTint(Color tint)
        {
            _view.SetTint(tint);
        }

        public void SetFallbackSize(Vector2 footprint, float height)
        {
            _view.SetFallbackSize(footprint, height);
            Lift(Root);
        }

        public void SetVisible(bool isVisible)
        {
            _view.SetVisible(isVisible);
        }

        public void Release()
        {
            _view.Release();
        }
    }
}
