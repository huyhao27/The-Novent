using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.Editor.UI
{
    /// <summary>
    /// Creates and places RectTransforms. Positions are insets from an anchor corner in 1920x1080 pixels,
    /// so layout code reads like the design: "58 from the left, 32 from the top".
    /// </summary>
    internal static class UiNodes
    {
        public static readonly Vector2 TopLeft = new(0f, 1f);
        public static readonly Vector2 Top = new(0.5f, 1f);
        public static readonly Vector2 TopRight = new(1f, 1f);
        public static readonly Vector2 Left = new(0f, 0.5f);
        public static readonly Vector2 Center = new(0.5f, 0.5f);
        public static readonly Vector2 Right = new(1f, 0.5f);
        public static readonly Vector2 BottomLeft = new(0f, 0f);
        public static readonly Vector2 Bottom = new(0.5f, 0f);
        public static readonly Vector2 BottomRight = new(1f, 0f);

        public static RectTransform Root(string name, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = LayerMask.NameToLayer("UI");
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        /// <param name="x">Inset from the anchor's side; from the centre it counts to the right.</param>
        /// <param name="y">Inset from the anchor's side; from the centre it counts upwards.</param>
        public static RectTransform At(Transform parent, string name, Vector2 anchor, float x, float y, float width, float height)
        {
            var rect = Root(name, width, height);
            rect.SetParent(parent, false);
            Place(rect, anchor, x, y);
            return rect;
        }

        public static void Place(RectTransform rect, Vector2 anchor, float x, float y)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = new Vector2(anchor.x > 0.5f ? -x : x, anchor.y > 0.5f ? -y : y);
        }

        public static RectTransform Fill(Transform parent, string name, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            var rect = Root(name, 0f, 0f);
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        /// <summary>An element of a layout group; 0 leaves a size to its content.</summary>
        public static RectTransform Item(Transform parent, string name, float width = 0f, float height = 0f, bool grows = false)
        {
            var rect = Root(name, width, height);
            rect.SetParent(parent, false);
            Size(rect, width, height, grows);
            return rect;
        }

        public static LayoutElement Size(RectTransform rect, float width, float height, bool grows = false)
        {
            if (!rect.TryGetComponent(out LayoutElement element))
            {
                element = rect.gameObject.AddComponent<LayoutElement>();
            }
            element.minWidth = element.preferredWidth = width > 0f ? width : -1f;
            element.minHeight = element.preferredHeight = height > 0f ? height : -1f;
            element.flexibleWidth = grows ? 1f : -1f;
            return element;
        }

        public static void IgnoreLayout(RectTransform rect)
        {
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        /// <summary>Children keep their own height and take the whole width.</summary>
        public static VerticalLayoutGroup Column(RectTransform rect, float spacing, int padding = 0, TextAnchor align = TextAnchor.UpperLeft, bool stretches = true)
        {
            var group = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            Setup(group, spacing, padding, align);
            group.childForceExpandWidth = stretches;
            return group;
        }

        /// <summary>Children keep their own width.</summary>
        public static HorizontalLayoutGroup Row(RectTransform rect, float spacing, int padding = 0, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var group = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            Setup(group, spacing, padding, align);
            return group;
        }

        public static GridLayoutGroup Grid(RectTransform rect, Vector2 cell, Vector2 spacing, int padding = 0)
        {
            var group = rect.gameObject.AddComponent<GridLayoutGroup>();
            group.cellSize = cell;
            group.spacing = spacing;
            group.padding = new RectOffset(padding, padding, padding, padding);
            return group;
        }

        /// <summary>The rect takes the size of its content.</summary>
        public static void Hug(RectTransform rect, bool width, bool height)
        {
            var fitter = rect.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = width ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = height ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
        }

        private static void Setup(HorizontalOrVerticalLayoutGroup group, float spacing, int padding, TextAnchor align)
        {
            group.spacing = spacing;
            group.padding = new RectOffset(padding, padding, padding, padding);
            group.childAlignment = align;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
        }

        public static TextAlignmentOptions ToTextAlignment(TextAnchor anchor)
        {
            return anchor switch
            {
                TextAnchor.UpperCenter => TextAlignmentOptions.Top,
                TextAnchor.UpperRight => TextAlignmentOptions.TopRight,
                TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
                TextAnchor.MiddleCenter => TextAlignmentOptions.Center,
                TextAnchor.MiddleRight => TextAlignmentOptions.Right,
                _ => TextAlignmentOptions.TopLeft
            };
        }
    }
}
