using Novent.Gameplay.Shared.StationViews;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    public sealed class WorldMarkers : IWorldMarkers
    {
        // Ships with every Unity build and falls back to the system fonts for Vietnamese letters.
        private const string BuiltinFont = "LegacyRuntime.ttf";

        private readonly Font _font;

        /// <param name="font">Null = Unity's built-in font.</param>
        public WorldMarkers(Font font)
        {
            _font = font != null ? font : Resources.GetBuiltinResource<Font>(BuiltinFont);
        }

        public IWorldLabel CreateLabel(Transform parent, float size, bool hasPlate = false,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<WorldLabel>();
            label.Build(_font, size, hasPlate, anchor);
            return label;
        }

        public IWorldBar CreateBar(Transform parent, Vector2 size, bool hasGaugeFrame = false)
        {
            var go = new GameObject("Bar");
            go.transform.SetParent(parent, false);
            var bar = go.AddComponent<WorldBar>();
            bar.Build(size, hasGaugeFrame);
            return bar;
        }
    }
}
