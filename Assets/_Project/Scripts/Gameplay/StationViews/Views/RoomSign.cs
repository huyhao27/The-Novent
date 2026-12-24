using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.StationViews;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>A room's name over its floor, its state below, and the arrow when it is the place to go.</summary>
    public sealed class RoomSign
    {
        private readonly string _roomId;
        private readonly Vector2 _center;
        private readonly StationViewsSettings _settings;
        private readonly IGameText _text;
        private readonly IWorldLabel _name;
        private readonly IWorldLabel _note;
        private readonly IWorldLabel _arrow;
        private RoomStatus _status;
        private bool _isHinted;

        public RoomSign(StationSpace space, IWorldMarkers markers, IGameText text, StationViewsSettings settings, Transform parent)
        {
            _roomId = space.Id;
            _center = space.Plan.Center;
            _settings = settings;
            _text = text;
            _name = markers.CreateLabel(parent, settings.SignSize);
            _name.SetText(text.Get("stationviews.name." + _roomId));
            _name.SetPosition(_center, settings.SignHeight);
            _note = markers.CreateLabel(parent, settings.NoteSize);
            _note.SetPosition(_center, settings.SignHeight - settings.NoteGap);
            _arrow = markers.CreateLabel(parent, settings.SignSize);
            _arrow.SetText(text.Get("stationviews.arrow"));
            _arrow.SetColor(settings.HintColor);
        }

        public void SetStatus(in RoomStatus status, bool isHinted)
        {
            _status = status;
            _isHinted = isHinted;
            _note.SetText(_text.Get(status.Note));
            _note.SetColor(_settings.StateColors[(int)status.State]);
            _arrow.SetVisible(isHinted);
        }

        public void Refresh(float time, bool isWalkerHere)
        {
            _name.SetColor(_isHinted ? _settings.HintColor : isWalkerHere ? _settings.SignColor : _settings.FarSignColor);
            // From afar only what can be acted on is worth reading.
            _note.SetVisible(isWalkerHere || _isHinted || _status.State == RoomState.Repairable);
            if (_isHinted)
            {
                var bob = Mathf.Sin(time * _settings.HintBob.y) * _settings.HintBob.x;
                _arrow.SetPosition(_center, _settings.SignHeight + _settings.NoteGap + bob);
            }
        }
    }
}
