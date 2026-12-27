using UnityEngine;

namespace Novent.UI.Map
{
    /// <summary>
    /// Zooming and dragging one map. Points are pixels from the middle of the window; the map never
    /// leaves a gap at the window's edge.
    /// </summary>
    public sealed class MapZoom
    {
        public const float MaxZoom = 4f;

        /// <summary>One notch of the wheel or one press of +.</summary>
        public const float Step = 1.25f;

        public const float GlideSeconds = 0.15f;

        private MapFrame _from = MapFrame.Whole;
        private float _since = float.NegativeInfinity;

        /// <summary>Where the last change is heading.</summary>
        public MapFrame Target { get; private set; } = MapFrame.Whole;

        public MapFrame At(float time)
        {
            var left = 1f - Mathf.Clamp01((time - _since) / GlideSeconds);
            return MapFrame.Lerp(_from, Target, 1f - left * left);
        }

        /// <param name="point">Stays where it is on the screen.</param>
        /// <param name="isInstant">No glide, for reduced motion.</param>
        public void Zoom(Vector2 window, float notches, Vector2 point, float time, bool isInstant)
        {
            var zoom = Mathf.Clamp(Target.Zoom * Mathf.Pow(Step, notches), 1f, MaxZoom);
            Go(window, zoom, point - (point - Target.Offset) * (zoom / Target.Zoom), time, isInstant);
        }

        public void ShowWhole(float time, bool isInstant)
        {
            Go(Vector2.zero, 1f, Vector2.zero, time, isInstant);
        }

        /// <summary>The map sticks to the pointer, so this never glides.</summary>
        public void Drag(Vector2 window, Vector2 delta, float time)
        {
            Go(window, Target.Zoom, Target.Offset + delta, time, true);
        }

        /// <param name="point">On the whole map.</param>
        public void CenterOn(Vector2 window, Vector2 point, float time, bool isInstant)
        {
            Go(window, Target.Zoom, -point * Target.Zoom, time, isInstant);
        }

        private void Go(Vector2 window, float zoom, Vector2 offset, float time, bool isInstant)
        {
            var slack = window * ((zoom - 1f) * 0.5f);
            var target = new MapFrame(zoom, new Vector2(
                Mathf.Clamp(offset.x, -slack.x, slack.x), Mathf.Clamp(offset.y, -slack.y, slack.y)));
            _from = isInstant ? target : At(time);
            _since = time;
            Target = target;
        }
    }
}
