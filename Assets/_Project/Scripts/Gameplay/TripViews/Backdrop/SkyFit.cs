using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>How large the sky picture must be and where its middle lies, so its edges never show.</summary>
    public readonly struct SkyFit
    {
        private SkyFit(float scale, Vector2 offset)
        {
            Scale = scale;
            Offset = offset;
        }

        public float Scale { get; }

        /// <summary>u on screen from the middle of the view.</summary>
        public Vector2 Offset { get; }

        public static SkyFit Of(BackdropSettings settings, Vector2 focus, Vector2 halfView, Vector2 mapCenter)
        {
            var slack = settings.SkyTravel * IsoView.Squash * settings.SkyParallax / 2f;
            var slackUp = slack * IsoView.Squash;
            var scale = Mathf.Max(
                2f * (halfView.x + slack) / settings.SkySize.x,
                2f * (halfView.y + slackUp) / settings.SkySize.y);
            var slide = -IsoView.ToScreen(focus - mapCenter) * settings.SkyParallax;
            return new SkyFit(scale, new Vector2(
                Mathf.Clamp(slide.x, -slack, slack), Mathf.Clamp(slide.y, -slackUp, slackUp)));
        }
    }
}
