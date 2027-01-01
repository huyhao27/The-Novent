using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>What every part of the port needs to draw itself.</summary>
    public sealed class PortKit
    {
        /// <param name="isPainted">A painting shows the room and everything that stands in it.</param>
        public PortKit(IVisualFactory factory, IWorldMarkers markers, IGameText texts, PortViewsSettings settings, Transform root,
            bool isPainted)
        {
            Factory = factory;
            Markers = markers;
            Texts = texts;
            Settings = settings;
            Root = root;
            IsPainted = isPainted;
        }

        public IVisualFactory Factory { get; }

        public IWorldMarkers Markers { get; }

        public IGameText Texts { get; }

        public PortViewsSettings Settings { get; }

        public Transform Root { get; }

        public bool IsPainted { get; }

        /// <summary>A ship, product or card: keeps its own colours whatever the light. With the size of the box shown when it has no art.</summary>
        public ISpriteView CreateSprite(Vector2 fallbackFootprint, float fallbackHeight)
        {
            var sprite = new BrightSprite(Factory.CreateSprite(Root));
            sprite.SetFallbackSize(fallbackFootprint, fallbackHeight);
            return sprite;
        }

        /// <summary>A machine or another part of the room, which the light falls on. Hidden where a painting shows it.</summary>
        public ISpriteView CreateScenery(Vector2 fallbackFootprint, float fallbackHeight)
        {
            var sprite = Factory.CreateSprite(Root);
            sprite.SetFallbackSize(fallbackFootprint, fallbackHeight);
            sprite.SetVisible(!IsPainted);
            return sprite;
        }

        public IWorldLabel CreateLabel(Vector2 plane, float height, bool hasPlate = false,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var label = Markers.CreateLabel(Root, Settings.TextSize, hasPlate, anchor);
            label.SetColor(Settings.Text);
            label.SetPosition(plane, height);
            return label;
        }

        public IWorldBar CreateBar(Vector2 plane, float height, Vector2 size, bool hasGaugeFrame = false)
        {
            var bar = Markers.CreateBar(Root, size, hasGaugeFrame);
            bar.SetPosition(plane, height);
            return bar;
        }
    }
}
