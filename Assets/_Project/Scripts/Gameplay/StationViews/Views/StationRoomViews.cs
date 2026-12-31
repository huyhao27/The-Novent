using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// Builds all rooms on one plan and shows their roofs around the local walker.
    /// </summary>
    public sealed class StationRoomViews : IDisposable
    {
        private readonly StationPlan _plan;
        private readonly StationViewsSettings _settings;
        private readonly SpaceFade _fade = new();
        private readonly StationDoors _doors;
        private readonly RoomRoofs _roofs;
        private readonly List<Room> _rooms = new();
        private readonly List<SpaceView> _ways = new();
        private readonly PaintedLibrary _library = new();
        private readonly PaintedRoomStage _paintings;
        private const string Surroundings = "surroundings";
        private const string Here = "here";
        // Band 0 is the roof of the hub, painted outside the room last walked into; then the hub's outside and floor.
        private const int HubOutsideBand = 1;
        private const int HubFloorBand = 2;
        private const int FirstRoomBand = 3;
        // Web 164 (tram/index.mjs): from this much on a place throws shadows.
        private const float CastingShare = 0.5f;
        private readonly List<PaintedPlace> _shown = new();
        private string _lastRoom;
        private readonly Func<string, float> _shareOf;

        // Another world shows at once, without fading from the last one.
        private bool _isCut;

        public StationRoomViews(StationPlan plan, StationBlocks blocks, IVisualFactory factory, StationViewsSettings settings,
            Transform parent, StationDoors doors)
        {
            _plan = plan;
            _doors = doors;
            _shareOf = ShareOf;
            _settings = settings;
            foreach (var space in plan.Spaces)
            {
                var view = new SpaceView(space, blocks, factory, settings, parent);
                if (view.IsRoom)
                {
                    _rooms.Add(new Room { View = view, Look = new SpaceLook(space.Id) });
                }
                else
                {
                    _ways.Add(view);
                }
            }
            _roofs = new RoomRoofs(plan, settings);
            Order(plan);
            _paintings = new PaintedRoomStage(_library, parent) { Filter = piece => !OxygenPumpView.StandsInFor(piece) };
        }

        /// <summary>A room was repaired around the walker.</summary>
        public event Action<string> Repaired;

        /// <summary>The room the walker is in, or the hub.</summary>
        public string Current { get; private set; }

        public string NamedRoom => _doors?.NamedRoom;

        private string RoofReference => _doors != null ? StationLayoutSettings.Hub : Current;

        /// <summary>The station is a painting; everything gray is hidden.</summary>
        public bool IsPainted => _paintings.PlaceOf(_doors != null ? StationLayoutSettings.Hub : Here) != null;

        /// <summary>The look of the current room by its id in SceneLight.csv, e.g. KH05-hong.</summary>
        public string Look { get; private set; }

        /// <summary>Another world: what changes with it was not repaired under the walker's eyes.</summary>
        public void Forget()
        {
            _isCut = true;
            foreach (var room in _rooms)
            {
                room.IsKnown = false;
            }
        }

        public void Refresh(IStation station, IStory story)
        {
            foreach (var way in _ways)
            {
                way.Show(true);
            }
            Room lit = null;
            foreach (var room in _rooms)
            {
                var id = room.View.Id;
                var isRepaired = room.Look.IsRepaired(station, story);
                var isNew = room.IsKnown && isRepaired && !room.IsRepaired;
                room.IsKnown = true;
                room.IsRepaired = isRepaired;
                // The hub is no room of the rules; it looks after itself.
                room.View.Show(id == StationLayoutSettings.Hub ? isRepaired : station.IsWorking(id));
                if (isNew && id == Current && id != StationLayoutSettings.Hub)
                {
                    lit = room;
                }
                // So that walking through a door does not wait for the disk.
                _library.Request(room.Look.PaintingOf(isRepaired));
            }
            ReadLook();
            if (lit != null)
            {
                Repaired?.Invoke(lit.View.Id);
            }
        }

        public void Step(string roomId, Vector2 position, float deltaTime, bool isMotionReduced)
        {
            var spaceId = roomId ?? StationLayoutSettings.Hub;
            if (spaceId != Current)
            {
                Current = spaceId;
                ReadLook();
            }

            if (_doors != null)
            {
                _doors.Step(roomId, position, deltaTime, isMotionReduced);
            }
            else
            {
                _fade.Show(spaceId);
                _fade.Step(deltaTime, isMotionReduced ? 0f : _settings.FadeSeconds);
            }
            _lastRoom = roomId ?? _lastRoom;
            Paint();
            foreach (var room in _rooms)
            {
                room.View.SetVisible(!IsPainted && ShareOf(room.View.Id) > 0f);
            }
            foreach (var way in _ways)
            {
                way.SetVisible(!IsPainted);
            }
        }

        public void Draw(StationCanvas canvas, in ViewWindow window, float time, float deltaTime)
        {
            var comfort = canvas.Comfort;
            _paintings.Refresh(window, time, deltaTime, comfort.HasLights, comfort.IsMotionReduced, comfort.IsFlickerReduced);
            if (IsPainted)
            {
                // Roofs next door and leaking pipes are in the paintings.
                return;
            }
            _roofs.Draw(canvas.Floor, RoofReference, _shareOf);
            foreach (var steam in _plan.Steam)
            {
                var room = Find(steam.SpaceId);
                var share = ShareOf(steam.SpaceId);
                if (share > 0f && !room.IsRepaired)
                {
                    SteamPainter.Draw(canvas.Floor, steam, comfort.IsMotionReduced ? 0f : time, share, _settings);
                }
            }
        }

        public float ShareOf(string spaceId) => _doors?.ShareOf(spaceId) ?? _fade.ShareOf(spaceId);

        public void DrawHint(ShapeBatch batch, string roomId)
        {
            _roofs.DrawHint(batch, roomId, RoofReference);
        }

        public float RoofHeightOf(string roomId)
        {
            return _roofs.HeightOf(roomId, RoofReference);
        }

        /// <summary>Something painted stands between the camera and this person.</summary>
        public bool Hides(Vector2 person)
        {
            _paintings.CollectShown(_shown, CastingShare);
            foreach (var place in _shown)
            {
                if (Cover.Hides(place, person))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Every open room brings its lamps, as strongly as it shows.</summary>
        public void Aim(PlaceLighting lighting)
        {
            lighting.Places.IsSideBySide = _doors != null && IsPainted;
            if (!lighting.Places.IsSideBySide)
            {
                lighting.Aim(Look);
                return;
            }
            foreach (var room in _rooms)
            {
                if (room.IsKnown)
                {
                    lighting.Aim(room.Look.IdOf(room.IsRepaired), ShareOf(room.View.Id));
                }
            }
        }

        public void AddCasters(PlaceLighting lighting)
        {
            if (!IsPainted)
            {
                Find(Current).View.AddCasters(lighting);
                return;
            }
            _paintings.CollectShown(_shown, CastingShare);
            foreach (var place in _shown)
            {
                foreach (var piece in place.Pieces)
                {
                    if (piece.Layer == PaintedLayer.Standing && !piece.IsWall && piece.Foot != null && piece.Foot.Length > 2)
                    {
                        lighting.AddCaster(ShadowCaster.Standing(piece.Foot, piece.Height));
                    }
                }
            }
        }

        public void Dispose()
        {
            _paintings.Dispose();
        }

        private void ReadLook()
        {
            if (Current == null)
            {
                return;
            }
            var room = Find(Current);
            if (room.IsKnown)
            {
                Look = room.Look.IdOf(room.IsRepaired);
            }
        }

        // Back rooms first, then the hub, front rooms over it, as web 164 composes them.
        private void Order(StationPlan plan)
        {
            var hub = plan.Space(StationLayoutSettings.Hub).Plan.Center;
            float Depth(Room room) => Vector2.Dot(plan.Space(room.View.Id).Plan.Center - hub, IsoView.PlaneAway);
            var farFirst = new List<Room>(_rooms);
            farFirst.Sort((a, b) => Depth(b).CompareTo(Depth(a)));
            var band = FirstRoomBand;
            foreach (var room in farFirst)
            {
                room.Order = room.View.Id == StationLayoutSettings.Hub
                    // What hangs on the hub's walls stays over the floors of the rooms.
                    ? new PaintedOrder { OutsideBand = HubOutsideBand, BaseBand = HubFloorBand, FloorBand = FirstRoomBand + _rooms.Count, StandingBias = 1 }
                    : new PaintedOrder { BaseBand = band, FloorBand = band, StandingBias = Depth(room) < -0.5f ? 2 : 0 };
                band++;
            }
        }

        private void Paint()
        {
            var isCut = _isCut;
            if (_doors == null)
            {
                // StationMovement.DoorInPlace 0: the picture swaps at the door, over the hub's surroundings.
                var hub = Find(StationLayoutSettings.Hub);
                var here = Find(Current);
                if (!hub.IsKnown || !here.IsKnown)
                {
                    return;
                }
                _paintings.Put(Surroundings, hub.Look.PaintingOf(hub.IsRepaired), new PaintedShares { Outside = 1f },
                    new PaintedOrder { OutsideBand = HubOutsideBand }, false);
                var order = new PaintedOrder { OutsideBand = FirstRoomBand, BaseBand = FirstRoomBand, FloorBand = FirstRoomBand };
                _paintings.Put(Here, here.Look.PaintingOf(here.IsRepaired),
                    new PaintedShares { Outside = 1f, Inside = 1f, SouthWalls = 1f }, order, !isCut);
                _isCut = false;
                return;
            }

            var hubShare = ShareOf(StationLayoutSettings.Hub);
            foreach (var room in _rooms)
            {
                if (!room.IsKnown)
                {
                    return;
                }
                var id = room.View.Id;
                var share = ShareOf(id);
                var shares = new PaintedShares { Inside = share, SouthWalls = share * share * share };
                if (id == StationLayoutSettings.Hub)
                {
                    shares.Outside = 1f;
                    shares.SouthWalls = share;
                }
                else if (id == _lastRoom)
                {
                    // Twice as dense as the hub is closed, so the dark under it never shows halfway.
                    shares.Outside = Mathf.Clamp01(2f * (1f - hubShare));
                }
                // A room nobody has come near is not built yet: loading them all at once would stall the way in.
                if (shares.Inside <= 0f && shares.Outside <= 0f && _paintings.PlaceOf(id) == null)
                {
                    continue;
                }
                _paintings.Put(id, room.Look.PaintingOf(room.IsRepaired), shares, room.Order, !isCut);
            }
            _isCut = false;
        }

        private Room Find(string spaceId)
        {
            foreach (var room in _rooms)
            {
                if (room.View.Id == spaceId)
                {
                    return room;
                }
            }
            throw new ArgumentException($"The station has no room '{spaceId}'.", nameof(spaceId));
        }

        private sealed class Room
        {
            public SpaceView View;
            public SpaceLook Look;
            public bool IsKnown;
            public bool IsRepaired;
            public PaintedOrder Order;
        }
    }
}
