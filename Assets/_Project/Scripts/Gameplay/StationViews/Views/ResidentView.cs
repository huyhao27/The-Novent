using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>A rescued person: legs that stand still and an upper body that breathes, cut from one sheet.</summary>
    public sealed class ResidentView
    {
        // A cell is 288 pixels with the feet in the middle, 18 above its lower edge; 216 pixels are 1 u.
        private const float CellSize = 288f / 216f;
        private const float FootShare = 18f / 288f;

        // Height in u of the name over the feet; people are about 1 u tall.
        private const float NameHeight = 1.75f;

        private const float BodyNearer = 0.02f;
        private const float WalkInSeconds = 1.2f;

        // They come in from the upper left, u on screen.
        private static readonly Vector2 s_walkIn = new(-0.727f, 0.545f);

        private readonly StationResident _resident;
        private readonly HashSet<string> _settled;
        private readonly ISheetView _legs;
        private readonly ISheetView _body;
        private readonly IWorldLabel _name;
        private readonly float _shift;
        private float _walkIn = 1f;
        private bool _isShown;

        /// <param name="settled">People who have come in once already; this one is added when it has.</param>
        public ResidentView(StationResident resident, HashSet<string> settled, IVisualFactory factory, IWorldMarkers markers, IGameText text,
            StationViewsSettings settings, Transform parent)
        {
            _resident = resident;
            _settled = settled;
            _shift = resident.Plan.Id.Length;
            _legs = Part(factory, parent);
            _body = Part(factory, parent);
            _name = markers.CreateLabel(parent, settings.NoteSize);
            _name.SetText(text.Get(resident.Plan.NameKey));
            _name.SetColor(settings.SignColor);
            Show(false);
        }

        /// <summary>The room this person is in.</summary>
        public string RoomId => _resident.RoomId;

        /// <param name="share">How much of their room shows: people behind closed doors are not seen.</param>
        public void Draw(float share, Vector2 walker, float time, float deltaTime, bool isCalm, string talkingTo)
        {
            var isShown = share > 0f && _resident.IsIn(RoomId);
            if (isShown && !_isShown && _settled.Add(_resident.Plan.Id))
            {
                _walkIn = _resident.IsAtPost ? 1f : 0f;
            }

            Show(isShown);
            if (!_isShown)
            {
                return;
            }

            _walkIn = isCalm ? 1f : Mathf.Min(1f, _walkIn + deltaTime / WalkInSeconds);
            var offset = s_walkIn * (1f - _walkIn);
            var position = _resident.Position + IsoView.PlaneRight * offset.x + IsoView.PlaneAway * (offset.y / IsoView.Squash);
            var (row, isFlipped) = ResidentMotion.Look(position, walker, _resident.IsAtPost && _resident.Plan.IsPostFlipped);
            var column = isCalm ? ResidentMotion.GestureColumn(0f, 0f) : ResidentMotion.GestureColumn(time, _shift);
            var breath = isCalm ? 0f : ResidentMotion.Breath(time, _shift);
            var tint = new Color(1f, 1f, 1f, _walkIn * share);

            _legs.Show(ResidentMotion.LegsColumn, row, isFlipped);
            _legs.SetTint(tint);
            _legs.SetPosition(position);
            _body.Show(column, row, isFlipped);
            _body.SetTint(tint);
            _body.SetPosition(position, breath / IsoView.Squash, BodyNearer);
            _name.SetPosition(position, NameHeight);
            // The talk prompt takes the same spot over the head.
            _name.SetVisible(share > 0.5f && talkingTo != _resident.Plan.Id);
        }

        private void Show(bool isShown)
        {
            _isShown = isShown;
            _legs.SetVisible(isShown);
            _body.SetVisible(isShown);
            _name.SetVisible(isShown);
        }

        private ISheetView Part(IVisualFactory factory, Transform parent)
        {
            var part = factory.CreateSheet(parent);
            part.Bind(_resident.Plan.SheetId, new SheetGrid(ResidentMotion.Columns, ResidentMotion.Rows,
                new Vector2(CellSize, CellSize), new Vector2(0.5f, FootShare)));
            ActorLayer.Lift(part.Root);
            return part;
        }
    }
}
