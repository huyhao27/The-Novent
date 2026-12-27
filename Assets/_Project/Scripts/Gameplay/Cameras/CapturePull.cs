using Novent.Gameplay.Shared.Cameras;
using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>Closes the view in on a creature in the beam, and lets it go again.</summary>
    public sealed class CapturePull
    {
        // Not multiples of each other, so the tremble never settles into a straight line.
        private const float SideRate = 71f;
        private const float RiseRate = 83f;
        private const float RiseShare = 0.7f;
        private const float SlipRate = 26f;

        private readonly CapturePullSettings _settings;
        private CaptureShot _shot;
        private bool _isHolding;
        private bool _isReturning;
        private bool _wasCaught;
        private float _time;
        private float _fromZoom;
        private float _fromShare;
        private float _limit;
        private float _tremble;
        private float _slip;

        public CapturePull(CapturePullSettings settings)
        {
            _settings = settings;
            Reset();
        }

        /// <summary>Share the view is closer by, before the frame of the screen limits it.</summary>
        public float Zoom { get; private set; }

        /// <summary>Share of the way from the player to the creature.</summary>
        public float Share { get; private set; }

        public bool IsActive => _isHolding || _isReturning;

        /// <summary>u to the right and up on screen; not for reduced motion.</summary>
        public Vector2 ScreenOffset
        {
            get
            {
                if (!IsActive)
                {
                    return Vector2.zero;
                }

                var along = IsoView.ToScreen(_shot.Creature - _shot.Player).normalized;
                return new Vector2(Mathf.Sin(_time * SideRate), Mathf.Cos(_time * RiseRate) * RiseShare) * _tremble
                    + along * (_slip * Mathf.Sin(_time * SlipRate));
            }
        }

        public void Reset()
        {
            _shot = default;
            _isHolding = _isReturning = _wasCaught = false;
            _time = _tremble = _slip = 0f;
            Zoom = Share = 0f;
            _limit = _settings.MaxZoom;
        }

        /// <summary>Call every frame while the beam holds.</summary>
        public void Hold(in CaptureShot shot)
        {
            if (!_isHolding || _shot.CreatureId != shot.CreatureId)
            {
                Start();
                _isHolding = true;
                _isReturning = false;
            }

            _shot = shot;
        }

        public void LetGo(bool isCaught)
        {
            if (!_isHolding)
            {
                return;
            }

            Start();
            _isHolding = false;
            _isReturning = true;
            _wasCaught = isCaught;
            _tremble = 0f;
        }

        public void Step(float deltaTime)
        {
            _time += deltaTime;
            if (_isHolding)
            {
                Close(deltaTime);
            }
            else if (_isReturning)
            {
                Return(deltaTime);
            }
        }

        /// <summary>Where the middle of the screen goes; the player is where the camera's target is now.</summary>
        public Vector2 Focus(Vector2 focus, Rect? bounds)
        {
            return IsActive ? CameraFraming.Clamp(focus + (_shot.Creature - _shot.Player) * Share, bounds) : focus;
        }

        /// <summary>The zoom that still keeps the player and the held creature on screen.</summary>
        public float SafeZoom(Vector2 focus, Vector2 player, Vector2 halfView, bool isCalm)
        {
            if (!IsActive)
            {
                return 0f;
            }

            var reach = Reach(player - focus, halfView);
            if (_isHolding)
            {
                reach = Mathf.Max(reach, Reach(_shot.Creature - focus, halfView));
            }

            return Mathf.Min(Zoom * (isCalm ? _settings.CalmShare : 1f), Mathf.Max(0f, _settings.SafeFrame / reach - 1f));
        }

        private void Start()
        {
            _time = 0f;
            _fromZoom = Zoom;
            _fromShare = Share;
        }

        private void Close(float deltaTime)
        {
            var goal = _shot.IsThreatened ? _settings.ThreatenedZoom : _settings.MaxZoom;
            var pace = (_settings.MaxZoom - _settings.ThreatenedZoom) / _settings.ThreatSeconds;
            _limit = Mathf.MoveTowards(_limit, goal, pace * deltaTime);
            var progress = Mathf.Clamp01(_shot.Progress);
            var zoom = Mathf.Lerp(_settings.NudgeZoom, _settings.MaxZoom, progress * progress);
            var share = Mathf.SmoothStep(0f, 1f, _time / _settings.NudgeSeconds);
            Zoom = Mathf.Lerp(_fromZoom, Mathf.Min(zoom, _limit), share);
            Share = Mathf.Lerp(_fromShare, _settings.CenterShare * progress, share);
            _tremble = _shot.IsSlipping
                ? 0f
                : _settings.Tremble * Mathf.InverseLerp(_settings.TrembleFrom, 1f, progress);
            _slip = Mathf.Lerp(_shot.IsSlipping ? _settings.SlipShake : 0f, _slip, Mathf.Exp(-deltaTime / _settings.SlipSeconds));
        }

        private void Return(float deltaTime)
        {
            var push = _wasCaught ? _settings.CatchSeconds : 0f;
            var share = (_time - push) / (_wasCaught ? _settings.CaughtReturnSeconds : _settings.ReturnSeconds);
            if (share >= 1f)
            {
                Reset();
                return;
            }

            _slip *= Mathf.Exp(-deltaTime / _settings.SlipSeconds);
            var left = 1f - Mathf.SmoothStep(0f, 1f, share);
            Share = _fromShare * left;
            Zoom = share < 0f
                ? _fromZoom + _settings.CatchZoom * (_time / push)
                : (_fromZoom + (_wasCaught ? _settings.CatchZoom : 0f)) * left;
        }

        // 1 = at the edge of the screen.
        private float Reach(Vector2 offset, Vector2 halfView)
        {
            var spot = IsoView.ToScreen(offset);
            return Mathf.Max((Mathf.Abs(spot.x) + _settings.SafeMargin) / halfView.x, (Mathf.Abs(spot.y) + _settings.SafeMargin) / halfView.y);
        }
    }
}
