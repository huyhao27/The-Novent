using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Items and specimens floating where someone lost them.</summary>
    public sealed class DropView : TripView
    {
        private const float RingRadius = 0.35f;

        private static readonly string s_alive = VisualStates.OfMood(CreatureMood.Calm);
        private static readonly string s_dead = VisualStates.OfMood(CreatureMood.Dead);

        private readonly MarkerSet _drops;

        public DropView(TripViewKit kit)
            : base(kit)
        {
            _drops = new MarkerSet(kit);
        }

        public override void Refresh(in TripFrame frame)
        {
            var drops = Kit.Game.Gear.Drops;
            _drops.Resize(drops.Count);
            for (var i = 0; i < drops.Count; i++)
            {
                if (drops[i].SceneId == Scene.Id)
                {
                    Draw(i, drops[i], frame);
                }
                else
                {
                    _drops.Hide(i);
                }
            }
        }

        protected override void OnLeave()
        {
            _drops.Clear();
        }

        private void Draw(int index, GroundDrop drop, in TripFrame frame)
        {
            var position = Vector2.LerpUnclamped(drop.PreviousPosition, drop.Position, frame.Alpha);
            var isDead = drop.Specimen is { IsLive: false };
            var marker = drop.Specimen is { } specimen
                ? Marker.Of(specimen.SpeciesId, specimen.IsLive ? s_alive : s_dead, position)
                : Marker.Of(drop.Item.ItemId, VisualStates.World, position);
            var pose = Kit.Floats.Pose(isDead ? FloatIds.DeadSpecimen : FloatIds.Pickup, drop.Id, position, frame.Time);
            marker.Height = pose.Height;
            marker.Tilt = pose.Tilt;
            marker.RingColor = Kit.Settings.Colors.Pickup;
            marker.RingRadius = RingRadius;
            _drops.Draw(index, marker, frame.Window);
        }
    }
}
