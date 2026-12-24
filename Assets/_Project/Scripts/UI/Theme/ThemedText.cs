using TMPro;
using UnityEngine;

namespace Novent.UI.Theme
{
    /// <summary>A text whose font, size and colour come from the theme.</summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    [ExecuteAlways]
    public sealed class ThemedText : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private TextStyle _style = TextStyle.Body;
        [SerializeField] private ColorRole _color = ColorRole.Text;

        private TextMeshProUGUI _label;

        public string Text => Label.text;

        private TextMeshProUGUI Label
        {
            get
            {
                if (_label == null)
                {
                    _label = GetComponent<TextMeshProUGUI>();
                }
                return _label;
            }
        }

        private void Awake()
        {
            Apply();
        }

        /// <summary>Shows the text; the mesh is rebuilt only when it changed.</summary>
        public void Set(string text)
        {
            text ??= string.Empty;
            if (Label.text != text)
            {
                Label.text = text;
            }
        }

        /// <summary>Same, and hides the object while there is nothing to say.</summary>
        public void SetOrHide(string text)
        {
            var hasText = !string.IsNullOrEmpty(text);
            if (gameObject.activeSelf != hasText)
            {
                gameObject.SetActive(hasText);
            }
            if (hasText)
            {
                Set(text);
            }
        }

        public void SetColor(ColorRole role)
        {
            if (_color != role)
            {
                _color = role;
                Apply();
            }
        }

        public void SetStyle(TextStyle style)
        {
            if (_style != style)
            {
                _style = style;
                Apply();
            }
        }

        public void Apply()
        {
            if (_theme == null)
            {
                return;
            }
            var entry = _theme.Text(_style);
            if (entry.Font != null)
            {
                Label.font = entry.Font;
            }
            Label.fontSize = entry.Size;
            Label.color = _theme.Color(_color);
        }
    }
}
