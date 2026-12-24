using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>A rescued person standing at their post.</summary>
    public sealed class ResidentView
    {
        private const string IdleState = "idle";

        private static readonly Vector2 s_fallbackFootprint = new(0.5f, 0.5f);

        // Height in u of the name over the feet; people are about 1 u tall.
        private const float NameHeight = 1.5f;

        private readonly ResidentPlan _plan;
        private readonly ISpriteView _body;
        private readonly IWorldLabel _name;

        public ResidentView(ResidentPlan plan, StationPlan station, IVisualFactory factory, IWorldMarkers markers, IGameText text,
            StationViewsSettings settings, Transform parent)
        {
            _plan = plan;
            var position = station.Space(plan.RoomId).Outline.ToPlane(plan.Position);
            _body = factory.CreateSprite(parent);
            _body.SetFallbackSize(s_fallbackFootprint, 1f);
            _body.SetFlip(plan.IsFacingLeft);
            _body.Show(plan.VisualId, IdleState);
            _body.SetPosition(position);
            _name = markers.CreateLabel(parent, settings.NoteSize);
            _name.SetText(text.Get(plan.NameKey));
            _name.SetColor(settings.SignColor);
            _name.SetPosition(position, NameHeight);
        }

        public void Refresh(IStory story)
        {
            var isHere = story.HasReached(_plan.MilestoneId);
            _body.SetVisible(isHere);
            _name.SetVisible(isHere);
        }
    }
}
