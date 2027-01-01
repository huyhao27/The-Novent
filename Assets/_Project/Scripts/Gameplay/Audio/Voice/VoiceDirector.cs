using System;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// Who speaks: the line on screen first, short messages only when nobody else does, and never the same
    /// kind of message twice in a short time.
    /// </summary>
    public sealed class VoiceDirector
    {
        private readonly ISpeech _speech;
        private readonly CueSettings _settings;
        private readonly Func<float> _random;
        private readonly double[] _spokenAt = new double[VoiceLines.GroupCount];
        private readonly int[] _lastLine = new int[VoiceLines.GroupCount];
        private double _now;
        private bool _isSceneLine;
        private LineGroup? _group;

        public VoiceDirector(ISpeech speech, CueSettings settings, Func<float> random)
        {
            _speech = speech ?? throw new ArgumentNullException(nameof(speech));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            Array.Fill(_spokenAt, double.NegativeInfinity);
            Array.Fill(_lastLine, -1);
        }

        /// <summary>The dialogue line on screen, or null.</summary>
        public string SceneLine { get; private set; }

        public void Step(float deltaTime)
        {
            _now += deltaTime;
        }

        /// <summary>Speaks a dialogue line when it comes on screen; when it leaves, it is cut off.</summary>
        public void Show(string lineId)
        {
            if (lineId == SceneLine)
            {
                return;
            }
            SceneLine = lineId;
            if (_isSceneLine)
            {
                _speech.StopSpeaking();
                _isSceneLine = false;
            }
            if (lineId != null)
            {
                _group = null;
                _isSceneLine = _speech.Speak(lineId);
            }
        }

        public bool SayGuest(string lineId)
        {
            if (SceneLine != null || _speech.IsSpeaking)
            {
                return false;
            }
            _group = null;
            _speech.SpeakGuest(lineId);
            return true;
        }

        /// <summary>Speaks a random line of the group. False when it has to stay quiet.</summary>
        public bool Say(LineGroup group)
        {
            var index = (int)group;
            if (SceneLine != null || _now - _spokenAt[index] < _settings.LineGapSeconds)
            {
                return false;
            }
            // Running out of Oxy is the one message that does not wait its turn.
            var isUrgent = group == LineGroup.OxygenLow && _group != LineGroup.OxygenLow;
            if (_speech.IsSpeaking && !isUrgent)
            {
                return false;
            }
            var lines = VoiceLines.Of(group);
            var last = _lastLine[index];
            var picked = Math.Min((int)(_random() * (last < 0 ? lines.Count : lines.Count - 1)), lines.Count - 1);
            if (last >= 0 && picked >= last)
            {
                picked = Math.Min(picked + 1, lines.Count - 1);
            }
            _spokenAt[index] = _now;
            _lastLine[index] = picked;
            _group = group;
            _speech.Speak(lines[picked]);
            return true;
        }
    }
}
