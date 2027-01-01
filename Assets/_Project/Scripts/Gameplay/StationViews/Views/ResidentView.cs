using System.Collections.Generic;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// A rescued person: a 3D body that walks about, or else legs that stand still and an upper body that
    /// breathes, cut from one sheet.
    /// </summary>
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
        private readonly ICharacterVisual _model;
        private readonly IWorldLabel _name;
        private readonly float _shift;
        private float _walkIn = 1f;
        private bool _isShown;

        /// <param name="settled">People who have come in once already; this one is added when it has.</param>
        public ResidentView(StationResident resident, HashSet<string> settled, IVisualFactory factory, IVisualCatalog catalog,
            IWorldMarkers markers, IGameText text, StationViewsSettings settings, StationPlan plan, Transform parent)
        {
            _resident = resident;
            _settled = settled;
            _shift = resident.Plan.Id.Length;
            var modelId = VisualIds.ResidentPrefix + resident.Plan.Id;
            if (ResidentRoutine.Has(resident.Plan.Id) && catalog.TryGet(modelId, VisualStates.Default, out var entry) && entry.Prefab != null)
            {
                Routine = new ResidentRoutine(resident, plan, Random.Range);
                _model = factory.CreateCharacter(parent, modelId, settings.CharacterAccent);
                ActorLayer.Lift(_model.Root);
            }
            else
            {
                _legs = Part(factory, parent);
                _body = Part(factory, parent);
            }
            _name = markers.CreateLabel(parent, settings.NoteSize);
            _name.SetText(text.Get(resident.Plan.NameKey));
            _name.SetColor(settings.SignColor);
            Show(false);
        }

        /// <summary>The room or the hub this person is in.</summary>
        public string SpaceId => _resident.RoomId ?? StationLayoutSettings.Hub;

        /// <summary>Null for one drawn from the 2D sheet, who stands still.</summary>
        public ResidentRoutine Routine { get; }

        public bool IsHere => _resident.IsHere;

        /// <param name="share">How much of their room shows: people behind closed doors are not seen.</param>
        public void Draw(float share, Vector2 walker, float time, float deltaTime, bool isCalm, string talkingTo)
        {
            var isShown = share > 0f && _resident.IsHere;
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
            _name.SetPosition(_resident.Position, NameHeight);
            // The talk prompt takes the same spot over the head.
            _name.SetVisible(share > 0.5f && talkingTo != _resident.Plan.Id);
            if (_model != null)
            {
                _model.SetPosition(_resident.Position);
                _model.SetFacing(Routine.Facing);
                _model.SetHeadTurn(Routine.HeadTurn);
                _model.SetPose(Routine.Pose);
                _model.SetAlpha(_walkIn * share);
                return;
            }

            var offset = s_walkIn * (1f - _walkIn);
            var position = _resident.Position + IsoView.PlaneRight * offset.x + IsoView.PlaneAway * (offset.y / IsoView.Squash);
            var (row, isFlipped) = ResidentMotion.Look(position, walker, _resident.IsAtPost && _resident.Plan.IsPostFlipped);
            var column = isCalm ? ResidentMotion.GestureColumn(0f, 0f) : ResidentMotion.GestureColumn(time, _shift);
            var breath = isCalm ? 0f : ResidentMotion.Breath(time, _shift);
            var tint = new Color(1f, 1f, 1f, _walkIn * share);
            _name.SetPosition(position, NameHeight);

            _legs.Show(ResidentMotion.LegsColumn, row, isFlipped);
            _legs.SetTint(tint);
            _legs.SetPosition(position);
            _body.Show(column, row, isFlipped);
            _body.SetTint(tint);
            _body.SetPosition(position, breath / IsoView.Squash, BodyNearer);
        }

        private void Show(bool isShown)
        {
            _isShown = isShown;
            _model?.SetVisible(isShown);
            _legs?.SetVisible(isShown);
            _body?.SetVisible(isShown);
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
