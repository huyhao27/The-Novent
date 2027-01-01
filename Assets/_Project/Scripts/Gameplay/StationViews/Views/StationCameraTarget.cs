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
    public sealed class StationCameraTarget : IDialogueCameraTarget
    {
        private readonly ICameraTarget _walker;
        private readonly ICameraRig _camera;
        private readonly StationViewsSettings _settings;
        private Vector2? _speaker;
        private bool _isPortraitLeft;

        public Vector2? Partner { get; private set; }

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
                var halfView = _camera.NormalHalfView;
                var focus = PictureFrame.Clamp(_walker.Position, _settings.PictureHalf, halfView, _settings.TopShare);
                return Application.isMobilePlatform && !ViewComfort.Current.IsMotionReduced
                    ? focus + SpeakerOffset(focus, halfView) : focus;
            }
        }

        public Vector2 DialogueCenter(Vector2 partner) => (partner + _walker.Position) * 0.5f;

        public Vector2 SpeakerOffset(Vector2 focus, Vector2 halfView) => _speaker.HasValue
            ? SpeakerFraming.OffsetOf(_speaker.Value, focus, halfView, _isPortraitLeft) : Vector2.zero;

        public Vector2 LookAhead => Vector2.zero;

        public static float SizeForRoom(string room, bool isInPlace, float stationSize, float roomSize)
        {
            return isInPlace || room == StationLayoutSettings.Hub || room == GameIds.RoomPort
                ? stationSize
                : roomSize;
        }

        /// <param name="speaker">Where the one who speaks stands; null = nobody in sight.</param>
        public void Listen(Vector2? speaker, bool isLocalSpeaker)
        {
            _speaker = isLocalSpeaker ? _walker.Position : speaker;
            _isPortraitLeft = !isLocalSpeaker;
            if (!isLocalSpeaker)
            {
                Partner = speaker;
            }
        }
    }
}
