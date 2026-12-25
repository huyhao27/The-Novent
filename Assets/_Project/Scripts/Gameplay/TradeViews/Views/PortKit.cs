using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.StationViews;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>What every part of the port needs to draw itself.</summary>
    public sealed class PortKit
    {
        public PortKit(IVisualFactory factory, IWorldMarkers markers, IGameText texts, PortViewsSettings settings, Transform root)
        {
            Factory = factory;
            Markers = markers;
            Texts = texts;
            Settings = settings;
            Root = root;
        }

        public IVisualFactory Factory { get; }

        public IWorldMarkers Markers { get; }

        public IGameText Texts { get; }

        public PortViewsSettings Settings { get; }

        public Transform Root { get; }

        /// <summary>A ship, product or card: keeps its own colours whatever the light. With the size of the box shown when it has no art.</summary>
        public ISpriteView CreateSprite(Vector2 fallbackFootprint, float fallbackHeight)
        {
            var sprite = new BrightSprite(Factory.CreateSprite(Root));
            sprite.SetFallbackSize(fallbackFootprint, fallbackHeight);
            return sprite;
        }

        /// <summary>A machine or another part of the room, which the light falls on.</summary>
        public ISpriteView CreateScenery(Vector2 fallbackFootprint, float fallbackHeight)
        {
            var sprite = Factory.CreateSprite(Root);
            sprite.SetFallbackSize(fallbackFootprint, fallbackHeight);
            return sprite;
        }

        public IWorldLabel CreateLabel(Vector2 plane, float height)
        {
            var label = Markers.CreateLabel(Root, Settings.TextSize);
            label.SetColor(Settings.Text);
            label.SetPosition(plane, height);
            return label;
        }

        public IWorldBar CreateBar(Vector2 plane, float height, Vector2 size)
        {
            var bar = Markers.CreateBar(Root, size);
            bar.SetPosition(plane, height);
            return bar;
        }
    }
}
