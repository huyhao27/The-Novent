using System;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>
    /// Six jets of white steam round a circle on the floor (web 164, veHoi): a new picture every tenth of a
    /// second, growing from 0.4 to full size and thinning out.
    /// </summary>
    public sealed class SteamJets : IDisposable
    {
        private const int Jets = 6;
        private const float PixelsPerUnit = 108f;

        // Anchor and size of each picture, px.
        private static readonly Vector4[] s_cuts = { new(9.5f, 112f, 18f, 113f), new(22f, 123f, 40f, 124f), new(25.5f, 134f, 49f, 135f) };

        private readonly Sprite[] _pictures = new Sprite[3];
        private readonly FlatPicture[] _jets = new FlatPicture[Jets];

        /// <param name="behind">Sorting order of the jets on the far side of the circle.</param>
        /// <param name="before">Sorting order of the jets on the near side.</param>
        public SteamJets(IVisualCatalog catalog, Transform parent, Shader shader, float radius, int behind, int before)
        {
            Radius = radius;
            for (var i = 0; i < _pictures.Length; i++)
            {
                _pictures[i] = catalog.TryGet("HATCH_Steam_" + (i + 1), VisualStates.Default, out var entry) ? entry.Sprite : null;
            }
            for (var i = 0; i < Jets; i++)
            {
                var isNear = IsoView.ToScreen(Way(i)).y < 0f;
                _jets[i] = new FlatPicture("Steam", parent, shader, false, isNear ? before : behind, true);
            }
        }

        private float Radius { get; }

        /// <param name="strength">0–1; 0 shows nothing.</param>
        public void Show(Vector2 center, float time, float strength)
        {
            var index = Mathf.FloorToInt(time / 0.1f) % 3;
            var cut = s_cuts[index];
            var scale = 0.4f + 0.6f * strength;
            var screen = FlatPicture.Around(cut.x, cut.y, cut.z, cut.w, PixelsPerUnit / scale);
            for (var i = 0; i < Jets; i++)
            {
                _jets[i].Show(_pictures[index], center + Way(i) * Radius, screen, strength > 0f ? Mathf.Min(1f, (1f - strength) * 3f) : 0f);
            }
        }

        public void Hide()
        {
            foreach (var jet in _jets)
            {
                jet.Hide();
            }
        }

        public void Dispose()
        {
            foreach (var jet in _jets)
            {
                jet.Dispose();
            }
        }

        private static Vector2 Way(int jet)
        {
            var angle = jet * Mathf.PI / 3f + 0.4f;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }
    }
}
