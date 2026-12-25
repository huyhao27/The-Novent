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

        public ResidentView(ResidentPlan plan, IVisualFactory factory, IWorldMarkers markers, IGameText text,
            StationViewsSettings settings, Transform parent)
        {
            _plan = plan;
            _body = factory.CreateSprite(parent);
            _body.SetFallbackSize(s_fallbackFootprint, 1f);
            _body.SetFlip(plan.IsFacingLeft);
            _body.Show(plan.VisualId, IdleState);
            ActorLayer.Lift(_body.Root);
            _body.SetPosition(plan.Position);
            _name = markers.CreateLabel(parent, settings.NoteSize);
            _name.SetText(text.Get(plan.NameKey));
            _name.SetColor(settings.SignColor);
            _name.SetPosition(plan.Position, NameHeight);
        }

        /// <param name="current">The room the walker is in: people behind closed doors are not seen.</param>
        public void Refresh(IStory story, string current)
        {
            var isHere = _plan.RoomId == current && story.HasReached(_plan.MilestoneId);
            _body.SetVisible(isHere);
            _name.SetVisible(isHere);
        }
    }
}
