using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The practice buoy: bobs until the first shot that reaches something, then bursts.</summary>
    public sealed class PracticeBuoyView : TripView
    {
        // Picture 324x360 px at 216 px per u, its point 0.4 up; it floats 0.55 u over the floor.
        private const float Width = 1.5f;
        private const float Height = 5f / 3f;
        private const float AnchorUp = 0.4f;
        private const float Float = 0.55f;
        private const float BurstSeconds = 0.62f;
        private const float FadeSeconds = 0.5f;

        private FlatPicture _picture;
        private Vector2? _spot;
        private float _burstLeft;
        private bool _isBroken;

        public PracticeBuoyView(TripViewKit kit)
            : base(kit)
        {
            EventBus<ToolFiredEvent>.Subscribe(HandleFired);
        }

        public override void Refresh(in TripFrame frame)
        {
            if (_picture == null || !(_spot is { } spot))
            {
                return;
            }
            _burstLeft -= frame.DeltaTime;
            if (_isBroken && _burstLeft <= 0f)
            {
                _picture.Hide();
                return;
            }
            var isCalm = Kit.Comfort.IsMotionReduced || Kit.Comfort.IsFlickerReduced;
            var bob = _isBroken || isCalm ? 0f : Mathf.Sin(frame.Time * 2f) * 0.08f;
            var grow = _isBroken && !isCalm ? 1f + 0.15f * Mathf.Min(1f, (BurstSeconds - _burstLeft) / 0.12f) : 1f;
            var size = new Vector2(Width, Height) * grow;
            var pivot = (Float + bob) * IsoView.Squash;
            var tilt = _isBroken || isCalm ? 0f : -Mathf.Sin(frame.Time * 1.3f) * (Mathf.PI / 60f);
            var screen = new Rect(-size.x / 2f, pivot - size.y * AnchorUp, size.x, size.y);
            var id = _isBroken ? "BUOY_Practice_Broken" : "BUOY_Practice_Normal";
            _picture.Show(Kit.Game.Catalog.TryGet(id, VisualStates.Default, out var entry) ? entry.Sprite : null,
                spot, screen, new Rect(0f, 0f, 1f, 1f), _isBroken ? Mathf.Min(1f, _burstLeft / FadeSeconds) : 1f,
                tilt, pivot);
        }

        protected override void OnEnter()
        {
            _isBroken = false;
            _spot = Services.TryGet<IStory>(out var story) && PracticeBuoy.IsWanted(story) ? PracticeBuoy.Spot(Scene) : null;
            var place = Kit.Paintings.Load(PaintedIds.Mooring);
            if (_picture == null && place != null)
            {
                _picture = new FlatPicture("Practice Buoy", Kit.Root, place.Shader, false, DrawOrder.Actors - 1, true);
            }
        }

        protected override void OnLeave()
        {
            _picture?.Hide();
        }

        public override void Dispose()
        {
            EventBus<ToolFiredEvent>.Unsubscribe(HandleFired);
            _picture?.Dispose();
            _picture = null;
        }

        private void HandleFired(ToolFiredEvent e)
        {
            if (!_spot.HasValue || _isBroken || Kit.Game.Flyers.Local?.Owner != e.Player)
            {
                return;
            }
            var isOnBuoy = e.IsPracticeHit;
            // Hitting anything at all shows they know how.
            if (!isOnBuoy && e.HitId == null)
            {
                return;
            }
            if (isOnBuoy)
            {
                _isBroken = true;
                _burstLeft = BurstSeconds;
            }
            else
            {
                _spot = null;
                _picture?.Hide();
            }
        }
    }
}
