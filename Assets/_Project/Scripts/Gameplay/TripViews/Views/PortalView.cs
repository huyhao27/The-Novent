using System.Collections.Generic;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Ways into another space, violet when open and gray when locked.</summary>
    public sealed class PortalView : TripView
    {
        private const float FillAlpha = 0.3f;
        private const float OutlineWidth = 0.06f;

        // Asking builds a text, so not every frame; a lock changes at most once a trip.
        private const float CheckSeconds = 0.5f;

        private readonly Vector2[] _corners = new Vector2[4];
        private readonly List<bool> _isOpen = new();
        private float _untilCheck;

        public PortalView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
            _untilCheck -= frame.DeltaTime;
            if (_untilCheck <= 0f)
            {
                Check();
            }
            for (var i = 0; i < _isOpen.Count; i++)
            {
                var area = Scene.Portals[i].Area;
                if (!frame.Window.Contains(area.center, area.size.magnitude))
                {
                    continue;
                }
                var color = _isOpen[i] ? Kit.Settings.Colors.Portal : Kit.Settings.Colors.Locked;
                Kit.Shapes.AddOutline(_corners, OutlineMath.Rectangle(_corners, area), true, OutlineWidth, color);
                color.a = FillAlpha;
                Kit.Shapes.AddGroundRectangle(area, color);
            }
        }

        protected override void OnEnter()
        {
            Check();
        }

        protected override void OnLeave()
        {
            _isOpen.Clear();
        }

        private void Check()
        {
            _untilCheck = CheckSeconds;
            _isOpen.Clear();
            for (var i = 0; i < Scene.Portals.Count; i++)
            {
                _isOpen.Add(Kit.Game.Map.CheckPortal(Scene.Portals[i].Id).IsOk);
            }
        }
    }
}
