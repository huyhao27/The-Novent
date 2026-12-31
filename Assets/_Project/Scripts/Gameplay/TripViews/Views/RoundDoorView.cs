using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// The round door in the floor of the mooring, drawn in code: a well, ten leaves that swing apart
    /// and a rim whose lamps run round.
    /// </summary>
    public sealed class RoundDoorView : TripView
    {
        private const int Leaves = 10;
        private const float Well = 1.75f;
        private const float Rim = 2.2f;
        private const float RimWidth = 0.3f;
        private const float LampSeconds = 1.7f;
        private const int Lamps = 7;

        private static readonly Color s_dark = new Color32(0x0E, 0x08, 0x1A, 0xFF);
        private static readonly Color s_leaf = new Color32(0x5B, 0x5E, 0x7C, 0xFF);
        private static readonly Color s_edge = new Color32(0x14, 0x15, 0x31, 0xFF);
        private static readonly Color s_gold = new Color32(0xFF, 0xB4, 0x3C, 0xFF);

        private readonly List<Vector2> _corners = new();
        private RoundDoor _door;

        public RoundDoorView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
            if (!(Scene.ReturnArea is Rect) || !(Kit.Game.Flyers.Local is { } flyer))
            {
                return;
            }
            // The leaves only follow this machine's player; who goes in is the rules' business.
            _door.Step(flyer.Position, flyer.Velocity.magnitude, frame.DeltaTime);
            var center = _door.Numbers.Position;

            var well = s_dark;
            Fill(Kit.Haze, center, Well, well);
            var glow = s_gold;
            glow.a = 0.15f + 0.45f * _door.Open;
            Kit.Haze.AddGlow(center.ToWorld(0.05f), Well, glow);

            if (_door.Open < 1f)
            {
                for (var i = 0; i < Leaves; i++)
                {
                    Leaf(center, i, _door.Open);
                }
            }

            Kit.Haze.AddGroundRing(center, Rim - RimWidth / 2f, RimWidth, s_edge);
            var isCalm = Kit.Comfort.IsMotionReduced;
            for (var i = 0; i < Lamps; i++)
            {
                var turn = (float)i / Lamps;
                var light = s_gold;
                light.a = isCalm ? 1f : 0.2f + 0.8f * Mathf.Max(0f, Mathf.Cos(2f * Mathf.PI * (frame.Time / LampSeconds - turn)));
                Kit.Shapes.AddGlow(At(center, turn, Rim - RimWidth / 2f).ToWorld(0.05f), 0.25f, light);
            }
        }

        protected override void OnEnter()
        {
            _door ??= new RoundDoor(DoorNumbers.Load(Kit.Game.Files));
            _door.Reset();
        }

        private static Vector2 At(Vector2 center, float turn, float radius)
        {
            var angle = turn * 2f * Mathf.PI;
            return center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }

        // A slice of the lid that shrinks towards the rim and twists as the door opens.
        private void Leaf(Vector2 center, int index, float open)
        {
            var from = (index + open) / Leaves;
            var to = (index + 0.94f + open) / Leaves;
            var inner = Well * open;
            _corners.Clear();
            _corners.Add(At(center, from, inner));
            _corners.Add(At(center, from, Well));
            _corners.Add(At(center, to, Well));
            _corners.Add(At(center, to, inner));
            Kit.Haze.AddGroundShape(_corners, s_leaf);
        }

        private void Fill(ShapeBatch batch, Vector2 center, float radius, Color color)
        {
            _corners.Clear();
            for (var i = 0; i < 2 * Leaves; i++)
            {
                _corners.Add(At(center, (float)i / (2 * Leaves), radius));
            }
            batch.AddGroundShape(_corners, color);
        }
    }
}
