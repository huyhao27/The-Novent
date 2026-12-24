using System.Collections.Generic;
using Novent.UI.Screens;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>Icon, arrow and distance at the screen edge for something out of sight.</summary>
    public sealed class EdgeArrow : MonoBehaviour
    {
        [Tooltip("Turned towards the target; its art points right.")]
        [SerializeField] private RectTransform _pointer;
        [SerializeField] private ThemedText _distance;

        private Shown<int> _shownDistance;

        /// <summary>False when the target is on screen, where it needs no arrow. Its place is added to the taken ones.</summary>
        public bool TryPlace(Rect area, float margin, float gap, List<Vector2> taken, Vector2 target)
        {
            if (!ScreenAnchor.TryClampToEdge(area, margin, ref target, out var angle))
            {
                return false;
            }
            target = ScreenAnchor.KeepApart(area, margin, gap, taken, target);
            taken.Add(target);
            transform.localPosition = target;
            _pointer.localRotation = Quaternion.Euler(0f, 0f, angle);
            return true;
        }

        public void ShowDistance(UiText text, int distance)
        {
            if (_shownDistance.Changes(distance))
            {
                _distance.Set(text.Get("ui.distance", distance));
            }
        }
    }
}
