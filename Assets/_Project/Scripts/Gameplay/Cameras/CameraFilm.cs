using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Simulation;
using UnityEngine;

namespace Novent.Gameplay.Cameras
{
    /// <summary>GD-184 desktop shots, their local gate, and the blend back to live play.</summary>
    public sealed class CameraFilm
    {
        public readonly struct Frame
        {
            public Frame(Vector2 focus, float size)
            {
                Focus = focus;
                Size = size;
            }

            public Vector2 Focus { get; }
            public float Size { get; }

            public static Frame Between(Frame from, Frame to, float focusShare, float sizeShare)
            {
                return new Frame(Vector2.Lerp(from.Focus, to.Focus, focusShare), Mathf.Lerp(from.Size, to.Size, sizeShare));
            }
        }

        private readonly CameraSettings _settings;
        private readonly ISimulation _simulation;
        private INetSession _session;
        private bool _isPaused;
        private string _waitingFor;
        private float _readyFor;
        private Frame _from;
        private Frame _shot;
        private Frame _home;
        private float _aspect;
        private float _out;
        private float _hold;
        private float _back;
        private float _zoomDelay;
        private float _zoomBack;
        private float _elapsed;
        private float _skipAfter;
        private string _title;
        private bool _isReturning;
        private bool _hasReturnPlan;
        private Vector2? _death;
        private Vector2 _body;
        private bool _isBodyMirrored;

        public CameraFilm(CameraSettings settings, ISimulation simulation = null)
        {
            _settings = settings;
            _simulation = simulation;
        }

        internal void RefreshPause()
        {
            if (_simulation == null)
            {
                return;
            }

            INetSession session = null;
            if (IsPlaying)
            {
                Services.TryGet(out session);
            }
            if (_session != session)
            {
                if (_session != null)
                {
                    _session.PlayerJoined -= HandleCrewChanged;
                    _session.PlayerLeft -= HandleCrewChanged;
                }
                _session = session;
                if (_session != null)
                {
                    _session.PlayerJoined += HandleCrewChanged;
                    _session.PlayerLeft += HandleCrewChanged;
                }
            }
            var isPaused = IsPlaying && INetSession.IsAlone(_session);
            if (_isPaused != isPaused)
            {
                _simulation.SetPaused(this, isPaused, affectsAudio: false);
                _isPaused = isPaused;
            }
        }

        private void HandleCrewChanged(PlayerId _) => RefreshPause();

        public bool IsPlaying { get; private set; }
        public bool HasFrame => IsPlaying || _isReturning;
        public Frame Current { get; private set; }
        public string Title => IsPlaying && _elapsed >= _out && _elapsed < _out + _hold ? _title : null;

        public BossFallFrame? BossFall
        {
            get
            {
                if (!IsPlaying || _death is not Vector2 death)
                {
                    return null;
                }

                var slow = _settings.FilmBossSlowSeconds * (1f - _settings.FilmBossSlowRate);
                var time = _elapsed - Mathf.Min(_elapsed, _settings.FilmBossSlowSeconds) * (1f - _settings.FilmBossSlowRate);
                var wait = Mathf.Clamp(_out - slow - _settings.FilmBossFallStarts, 0f, _settings.FilmBossFallWait);
                var share = Ease(time - _settings.FilmBossFallStarts - wait, _settings.FilmBossFallTravel);
                var isApproaching = _elapsed < _out || (_elapsed < _out + _hold
                    && (Current.Focus != _shot.Focus || Current.Size != _shot.Size));
                return new BossFallFrame(Vector2.Lerp(death, _body, share),
                    _settings.FilmBossFallTilt * share * (_isBodyMirrored ? -1f : 1f), share >= 1f, _isBodyMirrored,
                    _body, isApproaching, _elapsed < _settings.FilmBossSlowSeconds ? _settings.FilmBossSlowRate : 1f);
            }
        }

        public bool IsPlaceReady(string id, float seconds, bool isReady)
        {
            if (!isReady || id != _waitingFor)
            {
                _waitingFor = isReady ? id : null;
                _readyFor = 0f;
            }
            if (!isReady || id == null)
            {
                return false;
            }

            _readyFor += seconds;
            return _readyFor >= _settings.FilmPlaceReady;
        }

        public float TravelSeconds(Frame from, Frame to, float aspect)
        {
            var screen = IsoView.ToScreen(to.Focus - from.Focus).magnitude;
            var width = 2f * Mathf.Min(from.Size, to.Size) * aspect;
            // SmoothStep has a peak derivative of 1.5.
            return Mathf.Max(1.5f * Mathf.Abs(to.Size - from.Size) / _settings.FilmZoomRate,
                1.5f * screen / (width * _settings.FilmPanRate));
        }

        public void OpenPlace(Frame from, Frame home, Vector2 place, Vector2 player, string title, float aspect)
        {
            var size = Mathf.Max(home.Size, _settings.FilmPlaceSize);
            var duration = TravelSeconds(from, new Frame(place, size), aspect);
            var focus = Vector2.Lerp(from.Focus, place, duration > 0f ? _settings.FilmPlaceTravel / duration : 1f);
            var down = -IsoView.ToScreen(player - focus).y / (2f * size);
            var limit = down < 0f ? _settings.FilmFeetTop : _settings.FilmFeetBottom;
            var distance = Mathf.Abs(down);
            if (distance > limit && distance < limit + _settings.FilmFeetMargin)
            {
                focus = Vector2.Lerp(focus, player, 1f - limit / distance);
            }

            Open(from, new Frame(focus, size), home, _settings.FilmPlaceTravel, 0f, title, aspect);
        }

        public void OpenBoss(Frame from, Frame home, Vector2 death, Vector2 body, float aspect, bool isMirrored = false)
        {
            var down = Mathf.Max(0f, IsoView.ToScreen(death - body).y);
            var lift = _settings.FilmBossHeight - down / (2f * IsoView.Squash);
            Open(from, new Frame(body + IsoView.PlaneAway * lift, _settings.FilmBossSize),
                home, _settings.FilmBossTravel, _settings.FilmBossLock, null, aspect);
            _death = death;
            _body = body;
            _isBodyMirrored = isMirrored;
        }

        public bool TrySkip(bool wasPressed)
        {
            if (!IsPlaying || !wasPressed || _elapsed < _skipAfter)
            {
                return false;
            }

            Stop(true);
            return true;
        }

        public void Stop(bool easeBack)
        {
            _isReturning = easeBack && HasFrame;
            IsPlaying = false;
            RefreshPause();
            _death = null;
            _hasReturnPlan = false;
            _waitingFor = null;
            _readyFor = 0f;
            _elapsed = 0f;
        }

        public void Step(float seconds, Frame live, Vector2 player)
        {
            if (IsPlaying)
            {
                _elapsed += seconds;
                if (_elapsed < _out + _hold)
                {
                    var blend = Ease(_elapsed, _out);
                    MoveFrame(Frame.Between(_from, _shot, blend, blend), seconds);
                    return;
                }

                if (!_hasReturnPlan)
                {
                    _home = live;
                    _back = Mathf.Max(_back, TravelSeconds(_shot, _home, _aspect));
                    _hasReturnPlan = true;
                }
                var back = Ease(_elapsed - _out - _hold, _back);
                // The local flyer can still drift while the world runs.
                var target = Frame.Between(_shot, new Frame(live.Focus, _home.Size), back, back);
                var reached = MoveFrame(target, seconds);
                if (back >= 1f && reached)
                {
                    Stop(false);
                }
                return;
            }
            if (!_isReturning)
            {
                return;
            }

            if (!_hasReturnPlan)
            {
                _from = Current;
                _home = live;
                var screen = IsoView.ToScreen(player - _from.Focus);
                var limit = _settings.FilmReturnEdge * 2f * _from.Size;
                var isOutside = Mathf.Abs(screen.x) > limit * _aspect || Mathf.Abs(screen.y) > limit;
                var panTo = isOutside ? new Frame(live.Focus, _from.Size) : live;
                _back = Mathf.Max(_settings.FilmSkipReturn, TravelSeconds(_from, panTo, _aspect));
                _zoomDelay = isOutside ? _back : 0f;
                _zoomBack = isOutside ? Mathf.Max(_settings.FilmSkipReturn,
                    TravelSeconds(_from, new Frame(_from.Focus, live.Size), _aspect)) : _back;
                _hasReturnPlan = true;
            }
            _elapsed += seconds;
            var pan = Ease(_elapsed, _back);
            var zoom = Ease(_elapsed - _zoomDelay, _zoomBack);
            var goal = new Frame(live.Focus + (_from.Focus - _home.Focus) * (1f - pan),
                live.Size + (_from.Size - _home.Size) * (1f - zoom));
            var done = MoveFrame(goal, seconds);
            _isReturning = pan < 1f || zoom < 1f || !done;
        }

        private bool MoveFrame(Frame goal, float seconds)
        {
            // The player can move during the return. Keep both limits even when its endpoint moves.
            var size = Mathf.MoveTowards(Current.Size, goal.Size, _settings.FilmZoomRate * seconds);
            var offset = goal.Focus - Current.Focus;
            var distance = IsoView.ToScreen(offset).magnitude;
            var maxPan = 2f * Mathf.Min(Current.Size, size) * _aspect * _settings.FilmPanRate * seconds;
            var focus = distance > maxPan ? Current.Focus + offset * (maxPan / distance) : goal.Focus;
            Current = new Frame(focus, size);
            return distance <= maxPan && size == goal.Size;
        }

        private void Open(Frame from, Frame shot, Frame home, float travel, float skipAfter, string title, float aspect)
        {
            Stop(false);
            _aspect = aspect;
            _from = Current = from;
            _shot = shot;
            _out = Mathf.Max(travel, TravelSeconds(from, shot, aspect));
            _hold = _settings.FilmHold;
            _back = Mathf.Max(travel, TravelSeconds(shot, home, aspect));
            _skipAfter = skipAfter;
            _title = title;
            IsPlaying = true;
            RefreshPause();
        }

        private static float Ease(float elapsed, float seconds)
        {
            return Mathf.SmoothStep(0f, 1f, elapsed / seconds);
        }
    }
}
