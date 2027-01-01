using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// The round door in the floor of the mooring, in the layers of web 164 (veCua): floor patch, shaft, leaves,
    /// rim, seven lamps running round, their glow, the column of light and steam at the rim while it moves.
    /// </summary>
    public sealed class RoundDoorView : TripView
    {
        private const float PixelsPerUnit = 108f;
        private const float LampSeconds = 1.7f;
        private const int Lamps = 7;
        private const int Frames = 12;
        private const float SteamRadius = 2.2f;
        // Over every painted floor, under what stands on it.
        private const int Bottom = DrawOrder.Standing - 20;

        // Anchor and size of each picture, px (so-lieu/khai-bao-cua.json).
        private static readonly Vector4[] s_lamps =
        {
            new(-119.4f, 119.2f, 102f, 227f), new(37.6f, -1.8f, 259f, 151f), new(178.6f, -60.8f, 298f, 92f),
            new(222.6f, 62.2f, 176f, 206f), new(221.6f, 154.2f, 175f, 216f), new(197.6f, 163.2f, 330f, 102f),
            new(42.6f, 163.2f, 264f, 161f)
        };

        private readonly List<FlatPicture> _made = new();
        private readonly FlatPicture[] _lamps = new FlatPicture[Lamps];
        private FlatPicture _patch;
        private FlatPicture _shaft;
        private FlatPicture _leaves;
        private FlatPicture _rim;
        private FlatPicture _glow;
        private SteamJets _steam;
        private RoundDoor _door;
        private bool _isShut;

        public RoundDoorView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
            if (_steam == null || !(Scene.ReturnArea is Rect) || !(Kit.Game.Flyers.Local is { } flyer))
            {
                return;
            }
            // The leaves only follow this machine's player; who goes in is the rules' business.
            _door.Step(flyer.Position, flyer.Velocity.magnitude, frame.DeltaTime);
            var open = _door.Open;
            var cut = TripCut.Playing;
            if (cut is { } playing && playing.Leaves is { } leaves)
            {
                open = leaves;
                _isShut |= playing.IsOut;
            }
            else if (_isShut)
            {
                // Closed under the feet of who just came out, until they have been away.
                _isShut = !_door.IsArmed;
                _door.Shut();
                open = _door.Open;
            }

            var center = _door.Numbers.Position;
            _patch.Show(Picture("GATE_FloorPatch"), center, FlatPicture.Around(62f, -152f, 110f, 42f, PixelsPerUnit));
            _shaft.Show(Picture("GATE_Shaft"), center, FlatPicture.Around(196.6f, 141.2f, 395f, 281f, PixelsPerUnit));
            if (open < 1f)
            {
                _leaves.Show(Picture("GATE_Iris_Sheet"), center, FlatPicture.Around(188f, 133f, 376f, 266f, PixelsPerUnit),
                    FlatPicture.DoorFrame(Mathf.RoundToInt(open * (Frames - 1))));
            }
            else
            {
                _leaves.Hide();
            }
            _rim.Show(Picture("GATE_Rim"), center, FlatPicture.Around(245.6f, 178.2f, 488f, 351f, PixelsPerUnit));

            var isCalm = Kit.Comfort.IsMotionReduced;
            for (var i = 0; i < Lamps; i++)
            {
                var lit = isCalm ? 1f : 0.2f + 0.8f * Mathf.Max(0f, Mathf.Cos(2f * Mathf.PI * (frame.Time / LampSeconds - (float)i / Lamps)));
                var cutOf = s_lamps[i];
                _lamps[i].Show(Picture("GATE_Lamp_" + (i + 1)), center,
                    FlatPicture.Around(cutOf.x, cutOf.y, cutOf.z, cutOf.w, PixelsPerUnit), lit);
            }
            _glow.Show(Picture("GATE_Glow"), center, FlatPicture.Around(356.6f, 269.2f, 711f, 533f, PixelsPerUnit), 0.3f + 0.7f * open);
            Kit.Glow.AddSoftEllipse(center.ToWorld(2f), new Vector2(1.6f, 3.2f), 0f, new Color(1f, 0.75f, 0.35f, 0.2f + 0.08f * open));
            _steam.Show(center, frame.Time, isCalm || open >= 1f ? 0f : open);
        }

        protected override void OnEnter()
        {
            _door ??= new RoundDoor(DoorNumbers.Load(Kit.Game.Files));
            _door.Reset();
            _isShut = false;
            var place = Kit.Paintings.Load(PaintedIds.Mooring);
            if (_steam != null || place == null)
            {
                return;
            }
            _patch = Make("Door Patch", place.Shader, false, 0);
            _shaft = Make("Door Shaft", place.Shader, false, 1);
            _leaves = Make("Door Leaves", place.Shader, false, 2);
            _rim = Make("Door Rim", place.Shader, false, 3);
            for (var i = 0; i < Lamps; i++)
            {
                _lamps[i] = Make("Door Lamp", place.Shader, true, 4 + i);
            }
            _glow = Make("Door Glow", place.Shader, true, 4 + Lamps);
            _steam = new SteamJets(Kit.Game.Catalog, Kit.Root, place.Shader, SteamRadius, Bottom + 5 + Lamps, Bottom + 5 + Lamps);
        }

        protected override void OnLeave()
        {
            foreach (var picture in _made)
            {
                picture.Hide();
            }
            _steam?.Hide();
        }

        public override void Dispose()
        {
            foreach (var picture in _made)
            {
                picture.Dispose();
            }
            _made.Clear();
            _steam?.Dispose();
            _steam = null;
        }

        private FlatPicture Make(string name, Shader shader, bool isAdded, int layer)
        {
            var picture = new FlatPicture(name, Kit.Root, shader, isAdded, Bottom + layer);
            _made.Add(picture);
            return picture;
        }

        private Sprite Picture(string id)
        {
            return Kit.Game.Catalog.TryGet(id, VisualStates.Default, out var entry) ? entry.Sprite : null;
        }
    }
}
