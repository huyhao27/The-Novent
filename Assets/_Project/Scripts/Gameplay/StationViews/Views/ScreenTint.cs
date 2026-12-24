using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// A colour over the whole picture for the time of day. The placeholder shaders ignore lights, so
    /// tinting the picture is the only thing that reaches blocks, sprites and characters alike.
    /// </summary>
    public sealed class ScreenTint
    {
        // Under labels and bars, over everything else.
        private const int SortingOrder = 10;

        // Closer to the camera than anything in the scene.
        private const float Lift = 50f;

        // Covers the edges while the camera shakes.
        private const float Overlap = 1.2f;

        private readonly SpriteRenderer _sheet;

        public ScreenTint(Transform parent)
        {
            _sheet = MarkerSprites.Create("Day Tint", parent, SortingOrder);
            _sheet.transform.rotation = MarkerPlacement.Rotation;
            _sheet.enabled = false;
        }

        public void Show(Color tint)
        {
            _sheet.color = tint;
            _sheet.enabled = tint.a > 0f;
        }

        public void Refresh(ICameraRig camera)
        {
            var half = camera.HalfView * (2f * Overlap);
            _sheet.transform.position = IsoView.PushBack(camera.Focus.ToWorld(), -Lift);
            _sheet.transform.localScale = new Vector3(half.x, half.y, 1f);
        }
    }
}
