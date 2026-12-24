using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Plain white 1 x 1 u sprites, coloured and scaled by whoever uses them.</summary>
    public static class MarkerSprites
    {
        private static Sprite s_white;

        public static SpriteRenderer Create(string name, Transform parent, int sortingOrder)
        {
            if (s_white == null)
            {
                var texture = Texture2D.whiteTexture;
                s_white = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), texture.width);
                s_white.hideFlags = HideFlags.HideAndDontSave;
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = s_white;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }
    }
}
