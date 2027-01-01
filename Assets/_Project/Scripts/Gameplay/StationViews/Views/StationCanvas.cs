using System;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>What is drawn anew every frame in the station: roofs, shadows, the light sheet and the effects.</summary>
    public sealed class StationCanvas : IDisposable
    {
        // Behind every solid; an orthographic view does not show the distance.
        private const float BehindAll = 30f;

        private readonly ShapeBatch[] _batches;
        private readonly ShapeBatchRenderer[] _renderers;

        public StationCanvas(Transform root, Shader shader, IContentDatabase content)
        {
            Vfx = new VfxPlayer(new VfxTable(content.Rows("VfxProfile"), useWeb164Station: true), UnderActors, Top);
            _batches = new[] { Back, Floor, LightSheet, Glow, UnderActors, Top };
            var sheet = new ShapeBatchRenderer(root, shader, "Light", DrawOrder.LightSheet);
            sheet.Multiply();
            var glow = new ShapeBatchRenderer(root, shader, "Glow", DrawOrder.Glow);
            glow.Add();
            _renderers = new[]
            {
                new ShapeBatchRenderer(root, shader, "Back", DrawOrder.Sky),
                new ShapeBatchRenderer(root, shader, "Floor", DrawOrder.Haze),
                sheet,
                glow,
                new ShapeBatchRenderer(root, shader, "Under Actors", DrawOrder.UnderActors),
                new ShapeBatchRenderer(root, shader, "Top", DrawOrder.Top)
            };
        }

        /// <summary>Behind the station.</summary>
        public ShapeBatch Back { get; } = new();

        /// <summary>Roofs, steam and shadows: under the light.</summary>
        public ShapeBatch Floor { get; } = new();

        public ShapeBatch LightSheet { get; } = new();

        public ShapeBatch Glow { get; } = new();

        public ShapeBatch UnderActors { get; } = new();

        public ShapeBatch Top { get; } = new();

        public VfxPlayer Vfx { get; }

        /// <summary>The player's comfort options, read anew every frame.</summary>
        public IViewComfort Comfort { get; private set; } = ViewComfort.Current;

        public void Begin(in ViewWindow window, float deltaTime, Color outside)
        {
            Comfort = ViewComfort.Current;
            Vfx.Step(deltaTime, Comfort);
            foreach (var batch in _batches)
            {
                batch.Clear();
            }
            Back.AddSheet(IsoView.PushBack(window.Focus.ToWorld(), BehindAll), window.HalfView + Vector2.one, outside, outside);
        }

        public void End(ICameraRig camera)
        {
            Vfx.Draw();
            if (Vfx.TryTakeShake(out var distance, out var seconds))
            {
                camera.Shake(distance, seconds);
            }
            for (var i = 0; i < _batches.Length; i++)
            {
                _renderers[i].Upload(_batches[i], camera.Focus);
            }
        }

        public void Dispose()
        {
            foreach (var renderer in _renderers)
            {
                renderer.Dispose();
            }
        }
    }
}
