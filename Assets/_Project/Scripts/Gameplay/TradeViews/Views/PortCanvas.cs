using System;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>What is drawn anew every frame in the port: the sky, shadows, the light sheet and the effects.</summary>
    public sealed class PortCanvas : IDisposable
    {
        private readonly ShapeBatch[] _batches;
        private readonly ShapeBatchRenderer[] _renderers;

        public PortCanvas(Transform root, Shader shader, IContentDatabase content)
        {
            Vfx = new VfxPlayer(new VfxTable(content.Rows("VfxProfile")), UnderActors, Top);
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

        /// <summary>Behind the port.</summary>
        public ShapeBatch Back { get; } = new();

        /// <summary>Shadows: under the light.</summary>
        public ShapeBatch Floor { get; } = new();

        public ShapeBatch LightSheet { get; } = new();

        public ShapeBatch Glow { get; } = new();

        public ShapeBatch UnderActors { get; } = new();

        public ShapeBatch Top { get; } = new();

        public VfxPlayer Vfx { get; }

        /// <summary>The player's comfort options, read anew every frame.</summary>
        public IViewComfort Comfort { get; private set; } = ViewComfort.Current;

        public void Begin(float deltaTime)
        {
            Comfort = ViewComfort.Current;
            Vfx.Step(deltaTime, Comfort);
            foreach (var batch in _batches)
            {
                batch.Clear();
            }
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
