using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Doors slide apart into the wall; the socket beside one shows its power and lights the frame first.</summary>
    public sealed class DoorView : TripView
    {
        private const string Clamp = "Clamp";
        private const string Cable = "Cable";
        private const string Frame = "Frame";
        private const string Glow = "Glow";
        private const string Dust = "Dust";
        private const float SlideSeconds = 0.4f;
        // A leaf inside the wall must not share its top face.
        private const float Sink = 0.02f;
        private const float ClampReach = 0.26f;
        private const float SocketHeight = 0.67f;
        private const float DustHeight = 0.1f;
        private const float DustReach = 0.9f;
        private const float LampRadius = 0.12f;
        private const float LampGlow = 0.5f;
        private const float LampGlowAlpha = 0.45f;

        // The outlet hangs on the wall behind the post.
        private static readonly Vector2 s_outlet = new(-0.07f, 0.37f);

        private readonly List<Door> _doors = new();
        private readonly List<bool> _powered = new();

        public DoorView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
            for (var i = 0; i < _doors.Count; i++)
            {
                var door = _doors[i];
                if (door.Open != door.Solid.OpenShare)
                {
                    // A door without a socket opens at once in the rules and still slides here.
                    door.Open = Mathf.MoveTowards(door.Open, door.Solid.OpenShare, frame.DeltaTime / SlideSeconds);
                    Place(door);
                }
            }

            for (var i = 0; i < _powered.Count; i++)
            {
                Refresh(i, frame);
            }
        }

        protected override void OnEnter()
        {
            var isPainted = Kit.Paintings.Load(PaintedIds.CinderHull) != null;
            foreach (var solid in Scene.Doors)
            {
                var door = new Door { Solid = solid, Open = solid.OpenShare };
                _doors.Add(door);
                if (isPainted)
                {
                    continue;
                }

                for (var i = 0; i < door.Leaves.Length; i++)
                {
                    door.Leaves[i] = Kit.Game.Factory.CreateSolid(DoorLeaves.Leaf(solid, i * 2 - 1), Kit.Root);
                }

                Place(door);
            }

            foreach (var socket in Scene.Sockets)
            {
                _powered.Add(socket.IsPowered);
            }
        }

        protected override void OnLeave()
        {
            foreach (var door in _doors)
            {
                foreach (var leaf in door.Leaves)
                {
                    Object.Destroy(leaf);
                }
            }

            _doors.Clear();
            _powered.Clear();
        }

        private static void Place(Door door)
        {
            for (var i = 0; i < door.Leaves.Length && door.Leaves[i] != null; i++)
            {
                var way = DoorLeaves.Axis(door.Solid) * ((i * 2 - 1) * DoorLeaves.Reach(door.Solid) * door.Open);
                door.Leaves[i].transform.position = way.ToWorld(door.Open > 0f ? -Sink : 0f);
                door.Leaves[i].SetActive(door.Open < 1f);
            }
        }

        private void Refresh(int index, in TripFrame frame)
        {
            var socket = Scene.Sockets[index];
            var outlet = (socket.Position + s_outlet).ToWorld(SocketHeight);
            var color = socket.IsPowered ? Kit.Settings.Colors.Beacon : Kit.Settings.Colors.Locked;
            Kit.Shapes.AddGlow(outlet, LampRadius, color);
            if (socket.IsPowered)
            {
                color.a = LampGlowAlpha;
                Kit.Shapes.AddGlow(outlet, LampGlow, color);
            }

            if (socket.IsPowered && !_powered[index] && TryFind(socket.DoorId, out var door))
            {
                Power(socket, door);
            }

            _powered[index] = socket.IsPowered;
            if (Kit.Game.Interactions?.Hold is { } hold && hold.Option.Kind == InteractionKinds.PowerSocket &&
                hold.Option.TargetId == socket.DoorId)
            {
                Kit.Vfx.Sustain(VfxEvents.SocketHold, GameIds.PowerKey, null, ClampOf(socket, -1f), ClampOf(socket, 1f),
                    frame.DeltaTime, VfxArgs.Default);
            }
        }

        // An arc at the socket, a wave along the cable and round the frame; the table times them.
        private void Power(DoorSocket socket, MapSolid door)
        {
            var axis = DoorLeaves.Axis(door);
            var side = Vector2.Dot(socket.Position - door.Center, axis) < 0f ? -1f : 1f;
            Emit(Clamp, ClampOf(socket, -1f), ClampOf(socket, 1f));
            Emit(Cable, ClampOf(socket, -side), EdgeOf(door, side, SocketHeight));
            Emit(Frame, EdgeOf(door, side, door.Height), EdgeOf(door, -side, door.Height));
            Emit(Glow, EdgeOf(door, 1f, 0f), EdgeOf(door, 1f, door.Height));
            Emit(Glow, EdgeOf(door, 1f, door.Height), EdgeOf(door, -1f, door.Height));
            Emit(Glow, EdgeOf(door, -1f, door.Height), EdgeOf(door, -1f, 0f));
            Emit(Dust, door.Center.ToWorld(DustHeight), EdgeOf(door, DustReach, DustHeight));
            Emit(Dust, door.Center.ToWorld(DustHeight), EdgeOf(door, -DustReach, DustHeight));
        }

        private void Emit(string result, Vector3 from, Vector3 to)
        {
            Kit.Vfx.Emit(VfxEvents.DoorOpen, GameIds.PowerKey, result, from, to, VfxArgs.Default);
        }

        private static Vector3 ClampOf(DoorSocket socket, float side)
        {
            return (socket.Position + s_outlet + new Vector2(side * ClampReach, 0f)).ToWorld(SocketHeight);
        }

        private static Vector3 EdgeOf(MapSolid door, float side, float height)
        {
            return (door.Center + DoorLeaves.Axis(door) * (side * DoorLeaves.Reach(door))).ToWorld(height);
        }

        private bool TryFind(string doorId, out MapSolid door)
        {
            door = null;
            foreach (var entry in _doors)
            {
                door = entry.Solid.Id == doorId ? entry.Solid : door;
            }

            return door != null;
        }

        private sealed class Door
        {
            public readonly GameObject[] Leaves = new GameObject[2];
            public MapSolid Solid;
            public float Open;
        }
    }
}
