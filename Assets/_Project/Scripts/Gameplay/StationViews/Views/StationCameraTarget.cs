using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>
    /// Follows the walker without showing what lies beyond the picture of the station, and keeps whoever
    /// speaks clear of the dialogue box.
    /// </summary>
    public sealed class StationCameraTarget : ICameraTarget
    {
        private readonly ICameraTarget _walker;
        private readonly ICameraRig _camera;
        private readonly StationViewsSettings _settings;
        private Vector2? _speaker;
        private bool _isPortraitLeft;

        public StationCameraTarget(ICameraTarget walker, ICameraRig camera, StationViewsSettings settings)
        {
            _walker = walker;
            _camera = camera;
            _settings = settings;
        }

        public Vector2 Position
        {
            get
            {
                var focus = PictureFrame.Clamp(_walker.Position, _settings.PictureHalf, _camera.HalfView, _settings.TopShare);
                return _speaker.HasValue && !ViewComfort.Current.IsMotionReduced
                    ? focus + SpeakerFraming.OffsetOf(_speaker.Value, focus, _camera.HalfView, _isPortraitLeft)
                    : focus;
            }
        }

        public Vector2 LookAhead => Vector2.zero;

        public static float SizeForRoom(string room, bool isInPlace, float stationSize, float roomSize)
        {
            return isInPlace || room == StationLayoutSettings.Hub || room == GameIds.RoomPort
                ? stationSize
                : roomSize;
        }

        /// <param name="speaker">Where the one who speaks stands; null = nobody in sight.</param>
        public void Listen(Vector2? speaker, bool isPortraitLeft)
        {
            _speaker = speaker;
            _isPortraitLeft = isPortraitLeft;
        }
    }
}
