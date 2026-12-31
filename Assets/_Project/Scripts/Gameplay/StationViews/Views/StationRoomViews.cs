using System;
using System.Collections.Generic;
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
        private readonly List<ShadowCaster> _paintedCasters = new();
        private PaintedPlace _castersOf;
        private readonly Func<string, float> _shareOf;

        // The first picture of the station comes at once, every later one fades in.
        private bool _isCut = true;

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
            // shortcut: a painting still swaps whole at the door, until paintings can be cut along the roofs like web 164.
            _paintings = new PaintedRoomStage(_library, parent) { Filter = piece => !OxygenPumpView.StandsInFor(piece) };
        }

        /// <summary>A room was repaired around the walker.</summary>
        public event Action<string> Repaired;

        /// <summary>The room the walker is in, or the hub.</summary>
        public string Current { get; private set; }

        public string NamedRoom => _doors?.NamedRoom;

        private string RoofReference => _doors != null ? StationLayoutSettings.Hub : Current;

        /// <summary>The current room is a painting; everything gray is hidden.</summary>
        public bool IsPainted => _paintings.Shown != null;

        /// <summary>The look of the current room by its id in SceneLight.csv, e.g. KH05-hong.</summary>
        public string Look { get; private set; }

        /// <summary>Another world: what changes with it was not repaired under the walker's eyes.</summary>
        public void Forget()
        {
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
            _isCut = false;
            Room lit = null;
            foreach (var room in _rooms)
            {
                var id = room.View.Id;
                var isRepaired = room.Look.IsRepaired(station, story);
                var isNew = room.IsKnown && isRepaired && !room.IsRepaired;
                _isCut |= id == Current && !room.IsKnown;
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
            ShowCurrent();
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
                _isCut = Current == null;
                Current = spaceId;
                ShowCurrent();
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

        private float ShareOf(string spaceId) => _doors?.ShareOf(spaceId) ?? _fade.ShareOf(spaceId);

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
            return Cover.Hides(_paintings.Shown, person);
        }

        public void AddCasters(PlaceLighting lighting)
        {
            if (!IsPainted)
            {
                Find(Current).View.AddCasters(lighting);
                return;
            }
            foreach (var caster in _paintedCasters)
            {
                lighting.AddCaster(caster);
            }
        }

        public void Dispose()
        {
            _paintings.Dispose();
        }

        private void ShowCurrent()
        {
            if (Current == null)
            {
                return;
            }
            var room = Find(Current);
            if (!room.IsKnown)
            {
                // Its state is read in a moment; loading the wrong painting first would only take time.
                return;
            }
            Look = room.Look.IdOf(room.IsRepaired);
            _paintings.Show(room.Look.PaintingOf(room.IsRepaired), !_isCut);
            if (IsPainted)
            {
                var hub = Find(StationLayoutSettings.Hub);
                _paintings.SetSurroundings(hub.Look.PaintingOf(hub.IsRepaired));
            }
            if (_castersOf == _paintings.Shown)
            {
                return;
            }
            _castersOf = _paintings.Shown;
            _paintedCasters.Clear();
            if (_castersOf == null)
            {
                return;
            }
            foreach (var piece in _castersOf.Pieces)
            {
                if (piece.Layer == PaintedLayer.Standing && !piece.IsWall && piece.Foot != null && piece.Foot.Length > 2)
                {
                    _paintedCasters.Add(ShadowCaster.Standing(piece.Foot, piece.Height));
                }
            }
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
        }
    }
}
