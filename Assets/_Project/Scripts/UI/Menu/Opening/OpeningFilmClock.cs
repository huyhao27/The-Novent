using System;

namespace Novent.UI.Menu.Opening
{
    /// <summary>Local playback clock. Sound can hold a scene's final frame for a bounded time.</summary>
    public sealed class OpeningFilmClock
    {
        private const double Guard = 0.35;
        private const double MaxVoiceHold = 15;
        private static readonly double[] s_durations = { 5.5, 5, 5.5, 7, 5.5, 6, 4, 4.5 };
        private static readonly string[] s_lines =
        {
            "intro.k1", "intro.k2", "intro.k3", null, "intro.k4", "intro.k5", null, "intro.k6"
        };

        private double _hold;
        public int Scene { get; private set; } = 1;
        public double Time { get; private set; }
        public double Age { get; private set; }
        public bool IsDone { get; private set; }
        public bool IsAdvancing { get; private set; }
        public string Line => s_lines[Scene - 1];
        public double LineDelay => Scene == 1 || Scene == 8 ? 1 : 0;

        public static double Duration(int scene) => s_durations[scene - 1];

        public void Reset()
        {
            Scene = 1;
            Time = Age = _hold = 0;
            IsDone = IsAdvancing = false;
        }

        public void Step(double delta, int letters, bool isSpeaking)
        {
            if (IsDone)
            {
                return;
            }
            delta = Math.Clamp(delta, 0, 0.1);
            Age += delta;
            Time = Math.Min(Time + delta, Duration(Scene));
            if (Time < Duration(Scene))
            {
                return;
            }
            if (!IsAdvancing && Line != null && _hold < MaxVoiceHold
                && (isSpeaking || Age < LineDelay + letters / 15.0))
            {
                _hold += delta;
                return;
            }
            if (Scene == s_durations.Length)
            {
                SkipFilm();
                return;
            }

            Scene++;
            Time = Age = _hold = 0;
            IsAdvancing = false;
        }

        public bool SkipScene()
        {
            if (IsDone || IsAdvancing || Time < Guard)
            {
                return false;
            }
            Time = Duration(Scene);
            IsAdvancing = true;
            return true;
        }

        public void SkipFilm()
        {
            IsDone = true;
        }
    }
}
