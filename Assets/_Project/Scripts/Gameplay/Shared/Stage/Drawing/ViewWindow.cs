using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>The part of the play plane that is on screen: a rectangle turned by the camera yaw.</summary>
    public readonly struct ViewWindow
    {
        public ViewWindow(Vector2 focus, Vector2 halfView, float margin)
        {
            Focus = focus;
            HalfView = halfView;
            Margin = margin;
        }

        public Vector2 Focus { get; }

        /// <summary>u on screen, right and up.</summary>
        public Vector2 HalfView { get; }

        public float Margin { get; }

        /// <summary>Distance from the focus to the furthest visible corner, u on the plane.</summary>
        public float Reach => new Vector2(HalfView.x, HalfView.y / IsoView.Squash).magnitude + Margin;

        public bool Contains(Vector2 plane, float extra = 0f)
        {
            return Contains(plane, 0f, extra);
        }

        public bool Contains(Vector2 plane, float height, float extra)
        {
            var offset = IsoView.ToScreen(plane - Focus, height);
            var margin = Margin + extra;
            return Mathf.Abs(offset.x) <= HalfView.x + margin && Mathf.Abs(offset.y) <= HalfView.y + margin;
        }
    }
}
