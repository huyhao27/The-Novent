using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Follows the walker without showing what lies beyond the picture of the station.</summary>
    public sealed class StationCameraTarget : ICameraTarget
    {
        private readonly ICameraTarget _walker;
        private readonly ICameraRig _camera;
        private readonly StationViewsSettings _settings;

        public StationCameraTarget(ICameraTarget walker, ICameraRig camera, StationViewsSettings settings)
        {
            _walker = walker;
            _camera = camera;
            _settings = settings;
        }

        public Vector2 Position => PictureFrame.Clamp(_walker.Position, _settings.PictureHalf, _camera.HalfView, _settings.TopShare);

        public Vector2 LookAhead => Vector2.zero;
    }
}
