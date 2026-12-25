using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>A suit at rest outside keeps its place with small puffs.</summary>
    public sealed class IdlePuffView : TripView
    {
        public IdlePuffView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
            if (Scene.Id != SceneIds.Belt || Kit.Comfort.IsMotionReduced)
            {
                return;
            }

            var settings = Kit.Settings.Ambient;
            var flyers = Kit.Game.Flyers.All;
            for (var i = 0; i < flyers.Count; i++)
            {
                if (IsResting(flyers[i]) &&
                    IdlePuff.TryOf(frame.Time, i, settings.PuffPeriod, settings.PuffSeconds, out var puff))
                {
                    Draw(puff, Vector2.LerpUnclamped(flyers[i].PreviousPosition, flyers[i].Position, frame.Alpha), settings);
                }
            }
        }

        private void Draw(in IdlePuff puff, Vector2 place, AmbientSettings settings)
        {
            var center = place.ToWorld(settings.PuffHeight);
            var color = settings.Puff;
            for (var dot = 0; dot < IdlePuff.Dots; dot++)
            {
                var offset = puff.Offset(dot);
                color.a = settings.PuffAlpha * puff.Alpha(dot);
                Kit.Shapes.AddSoftEllipse(
                    center + IsoView.Right * offset.x + IsoView.Up * offset.y, Vector2.one * puff.Radius(dot), 0f, color);
            }
        }

        private bool IsResting(IFlyer flyer)
        {
            var isBusy = flyer == Kit.Game.Flyers.Local && Kit.Game.Interactions?.Hold != null;
            return !isBusy && flyer.State == FlyerState.Flying && flyer.Velocity.magnitude <= Kit.Settings.Motion.IdleSpeed;
        }
    }
}
