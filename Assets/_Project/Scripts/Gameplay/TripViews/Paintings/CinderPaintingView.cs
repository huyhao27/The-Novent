using System.Collections.Generic;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>
    /// The painted rooms of Cinder. A room is not seen before its door begins to open; a wall between two rooms
    /// shows the side one stands on.
    /// </summary>
    public sealed class CinderPaintingView : TripView
    {
        private readonly List<PaintedView> _views = new();
        private readonly List<PaintedDoorView> _doors = new();
        private readonly PaintedRooms _rooms = new();
        private readonly Dictionary<string, FloorOutline> _floors = new();

        public CinderPaintingView(TripViewKit kit)
            : base(kit)
        {
        }

        public override void Refresh(in TripFrame frame)
        {
            if (Scene.Id == SceneIds.Belt || _views.Count == 0)
            {
                return;
            }

            FindRoom();
            _rooms.Reset();
            foreach (var door in Scene.Doors)
            {
                if (door.OpenShare <= 0f && door.IsBlocking)
                {
                    _rooms.Close(door.Id, PaintedIds.Behind(door.Id));
                }
            }

            foreach (var view in _views)
            {
                view.Refresh(frame.Window, frame.Time, 1f, Kit.Comfort.HasLights, Kit.Comfort.IsMotionReduced,
                    Kit.Comfort.IsFlickerReduced, null, Vector2.zero);
            }

            foreach (var door in _doors)
            {
                door.Refresh(_rooms, frame.DeltaTime);
            }
        }

        protected override void OnEnter()
        {
            if (Scene.Id == SceneIds.Belt)
            {
                return;
            }

            _floors.Clear();
            _rooms.Here = null;
            foreach (var zone in Scene.Zones)
            {
                var corners = new Vector2[zone.Outline.Count];
                for (var i = 0; i < corners.Length; i++)
                {
                    corners[i] = zone.Outline[i];
                }

                _floors[zone.Id] = new FloorOutline(corners);
            }

            if (_views.Count == 0)
            {
                Show(PaintedIds.CinderHull);
                foreach (var zone in Scene.Zones)
                {
                    Show(zone.Id);
                }
            }
        }

        protected override void OnLeave()
        {
            foreach (var view in _views)
            {
                view.Hide();
            }

            foreach (var door in _doors)
            {
                door.Hide();
            }
        }

        public override void Dispose()
        {
            foreach (var view in _views)
            {
                view.Dispose();
            }

            foreach (var door in _doors)
            {
                door.Dispose();
            }
        }

        private void Show(string id)
        {
            var place = Kit.Paintings.Load(id);
            if (place == null)
            {
                return;
            }

            var view = new PaintedView(place, Kit.Root, _views.Count);
            view.SetRank(id == PaintedIds.CinderHull ? 0 : 1);
            view.Filter = piece => _rooms.IsShown(id, piece);
            _views.Add(view);
            foreach (var piece in place.Pieces)
            {
                foreach (var door in Scene.Doors)
                {
                    if (piece.DoorId == door.Id)
                    {
                        _doors.Add(new PaintedDoorView(id, piece, door, place.Shader, Kit.Root));
                    }
                }
            }
        }

        // In a doorway the last room stays.
        private void FindRoom()
        {
            foreach (var floor in _floors)
            {
                if (floor.Value.Contains(Kit.LocalPosition))
                {
                    _rooms.Here = floor.Key;
                    return;
                }
            }

            _rooms.Here ??= Scene.Zones.Count > 0 ? Scene.Zones[0].Id : null;
        }
    }
}
