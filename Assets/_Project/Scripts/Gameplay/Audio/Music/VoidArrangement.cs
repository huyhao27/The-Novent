using System;
using UnityEngine;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// The song outside: the theme comes, rests and sometimes everything falls silent. Going into another area
    /// or coming home brings the theme back early; danger ends a silence.
    /// </summary>
    public sealed class VoidArrangement
    {
        private const int HomeSteps = 20;
        private const float HomeCurve = 1.5f;

        // Seconds until a layer is as good as fully there, by how it was composed; a fade takes three time constants.
        private const float PadSeconds = 4f / 3f;
        private const float ThemeSeconds = 2f / 3f;
        private const float MidSeconds = 2f;
        private const float FarSeconds = 8f / 3f;
        private const float HomeSeconds = 0.5f;
        private const float DangerInSeconds = 0.33f;
        private const float DangerOutSeconds = 2f;

        private readonly IMusicOutput _output;
        private readonly MusicSettings _settings;
        private readonly Func<float> _random;

        private double _phaseEnd;
        private double _restEnd;
        private double _dangerEnd;
        private double _areaSince;
        private string _area;
        private string _areaSeen;
        private bool _hasArea;
        private bool _isNearHome;
        private int _rounds;

        public VoidArrangement(IMusicOutput output, MusicSettings settings, Func<float> random)
        {
            _output = output;
            _settings = settings;
            _random = random;
        }

        public VoidPhase Phase { get; private set; }

        /// <summary>The player just went out.</summary>
        public void Reset()
        {
            Phase = VoidPhase.None;
            _rounds = 0;
            _hasArea = false;
            _isNearHome = true;
            _dangerEnd = 0.0;
        }

        /// <summary>Danger counts from before the song starts.</summary>
        public void Watch(double now, bool isInDanger)
        {
            if (isInDanger)
            {
                _dangerEnd = now + _settings.DangerHold;
            }
        }

        public void Step(double now, float length, in MusicScene scene)
        {
            var isNearHome = scene.HomeDistance >= 0f && scene.HomeDistance < _settings.HomeDistance;
            var isComingHome = isNearHome && !_isNearHome;
            _isNearHome = isNearHome;
            var isDanger = now < _dangerEnd;
            ChangePhase(now, length, FollowArea(now, scene.AreaId) || isComingHome, isDanger);
            SetLayers(scene, isDanger);
        }

        private bool FollowArea(double now, string area)
        {
            if (!_hasArea)
            {
                _hasArea = area != null;
                _area = _areaSeen = area;
                return false;
            }
            if (area != _areaSeen)
            {
                _areaSeen = area;
                _areaSince = now;
            }
            if (_areaSeen == _area || now - _areaSince < _settings.AreaDelay)
            {
                return false;
            }
            _area = _areaSeen;
            _hasArea = _area != null;
            return true;
        }

        private void ChangePhase(double now, float length, bool wantsTheme, bool isDanger)
        {
            var isOver = now >= _phaseEnd;
            if (Phase == VoidPhase.None || (wantsTheme && Phase != VoidPhase.Theme) || (isOver && Phase == VoidPhase.Rest))
            {
                Phase = VoidPhase.Theme;
                _phaseEnd = now + length;
            }
            else if (Phase == VoidPhase.Silence)
            {
                if (isDanger || isOver)
                {
                    Phase = VoidPhase.Rest;
                    _phaseEnd = _restEnd;
                }
            }
            else if (isOver)
            {
                _rounds++;
                _restEnd = now + Between(_settings.ThemeRest);
                var isSilent = _rounds % 2 == 0 && !isDanger;
                Phase = isSilent ? VoidPhase.Silence : VoidPhase.Rest;
                _phaseEnd = isSilent ? now + Between(_settings.Silence) : _restEnd;
            }
        }

        private void SetLayers(in MusicScene scene, bool isDanger)
        {
            var hasPad = Phase != VoidPhase.Silence;
            var isFar = _area == MusicIds.Far;
            var full = _settings.VoidLevel;
            var level = scene.Oxygen <= _settings.FadeOxygen ? full * _settings.FadedLevel : full;
            _output.SetLayer(MusicIds.Pad, hasPad ? level : 0f, PadSeconds);
            _output.SetLayer(MusicIds.Theme,
                Phase == VoidPhase.Theme && scene.Oxygen > _settings.ThemeOxygen ? level : 0f, ThemeSeconds);
            _output.SetLayer(MusicIds.Mid, hasPad && (isFar || _area == MusicIds.Mid) ? level : 0f, MidSeconds);
            _output.SetLayer(MusicIds.Far, hasPad && isFar ? level : 0f, FarSeconds);

            var hasDanger = isDanger && scene.Oxygen > _settings.FadeOxygen;
            _output.SetLayer(MusicIds.Danger, hasDanger ? full : 0f, hasDanger ? DangerInSeconds : DangerOutSeconds);
            _output.SetLayer(MusicIds.Home, full * HomeLevel(scene.HomeDistance), HomeSeconds);
        }

        // In steps, so the fade is not restarted every frame.
        private float HomeLevel(float distance)
        {
            if (distance < 0f)
            {
                return 0f;
            }
            var near = Mathf.InverseLerp(_settings.HomeDistance, _settings.HomeFullDistance, distance);
            return Mathf.Round(Mathf.Pow(near, HomeCurve) * HomeSteps) / HomeSteps;
        }

        private float Between(Vector2 range)
        {
            return Mathf.Lerp(range.x, range.y, _random());
        }
    }
}
