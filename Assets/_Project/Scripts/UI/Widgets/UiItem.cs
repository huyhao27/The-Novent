using System;
using Novent.UI.Screens;
using Novent.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Novent.UI.Widgets
{
    /// <summary>
    /// Draws one ItemModel. Rows, cards, slots and tabs are prefabs of this one class that differ in
    /// layout and frame art; parts a prefab does not have are skipped.
    /// </summary>
    public sealed class UiItem : MonoBehaviour,
        ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler, IMoveHandler
    {
        private static readonly string[] s_markSprites =
        {
            null, "Badge_Enough", "Badge_Missing", "Badge_Locked", "Badge_NeedsRepair", "Badge_Warning", "Pin"
        };

        [SerializeField] private UiTheme _theme;
        [SerializeField] private Button _button;
        [SerializeField] private ThemedImage _frame;

        [Tooltip("Frame sprites: Family_Normal, _Selected, _Locked and _Empty.")]
        [SerializeField] private string _frameFamily = "Row";

        [Tooltip("On a cream frame the status colours are the dark ink ones.")]
        [SerializeField] private bool _isOnCream;

        [Tooltip("The texts lie outside the frame and keep the colours of the prefab.")]
        [SerializeField] private bool _keepsTextColors;

        [SerializeField] private Image _icon;
        [SerializeField] private ThemedText _title;
        [SerializeField] private ThemedText _subtitle;
        [SerializeField] private ThemedText _value;

        [Tooltip("Backing drawn behind the value; goes away with it.")]
        [SerializeField] private GameObject _valueFrame;
        [SerializeField] private ThemedImage _mark;
        [SerializeField] private GameObject _starRow;
        [SerializeField] private ThemedImage[] _stars = Array.Empty<ThemedImage>();
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Shown while hovered or focused.")]
        [SerializeField] private GameObject _focus;

        [Tooltip("Shown while selected, for layouts whose frame has no selected art.")]
        [SerializeField] private GameObject _selectMark;

        [Tooltip("Optional: buttons that change the value. Left and right on the focused item then do the same.")]
        [SerializeField] private Button _decrease;
        [SerializeField] private Button _increase;

        [SerializeField, Range(0f, 1f)] private float _dimmedAlpha = 0.5f;

        private const float SwatchScale = 0.45f;

        private bool _isCream;
        private Color? _iconColor;
        private bool _isHovered;
        private bool _isFocused;

        public event Action<UiItem> Clicked;

        public event Action<UiItem> Focused;

        public event Action Unfocused;

        /// <summary>The pointer came over it or left it.</summary>
        public event Action<UiItem, bool> Hovered;

        /// <summary>The value should go one back (-1) or on (+1).</summary>
        public event Action<UiItem, int> Stepped;

        public ItemModel Model { get; private set; }

        /// <summary>Plain lines have no button.</summary>
        public bool CanFocus => _button != null;

        private void Awake()
        {
            if (_button != null)
            {
                _button.onClick.AddListener(() => Clicked?.Invoke(this));
            }
            if (_decrease != null && _increase != null)
            {
                _decrease.onClick.AddListener(() => StepByMouse(-1));
                _increase.onClick.AddListener(() => StepByMouse(1));
            }
            ShowFocus();
        }

        private void OnDisable()
        {
            _isHovered = false;
            _isFocused = false;
            ShowFocus();
        }

        public void Bind(ItemModel model)
        {
            Model = model;
            // The selected frames are cream whatever the normal ones are; flat gray-box frames stay dark.
            _isCream = _isOnCream || (model.IsSelected && _frame != null && _theme != null && _theme.Sprite(_frameFamily + "_Selected") != null);
            BindFrame(model);
            if (_icon != null)
            {
                var sprite = model.IsEmpty ? null : UiIcons.Find(_theme, model.IconId);
                _icon.sprite = sprite;
                _icon.enabled = sprite != null;
                BindSwatch(sprite == null && _theme != null ? model.Swatch : null);
            }
            Set(_title, model.Title);
            Set(_subtitle, model.Subtitle);
            Set(_value, model.Value);
            if (_valueFrame != null)
            {
                _valueFrame.SetActive(!string.IsNullOrEmpty(model.Value));
            }
            if (!_keepsTextColors)
            {
                SetColor(_title, _isCream ? ColorRole.Ink : model.IsLocked ? ColorRole.Locked : ColorRole.Text);
                SetColor(_subtitle, _isCream ? ColorRole.InkSecondary : ColorRole.TextSecondary);
                SetColor(_value, ValueColor(model.Mark));
            }
            BindMark(model.Mark);
            BindStars(model.Stars);
            if (_group != null)
            {
                _group.alpha = model.IsDimmed ? _dimmedAlpha : 1f;
            }
            if (_selectMark != null)
            {
                _selectMark.SetActive(model.IsSelected);
            }
        }

        // A flat square in place of a picture; the icon gets its own colour and size back afterwards.
        private void BindSwatch(ColorRole? swatch)
        {
            if (swatch.HasValue)
            {
                _iconColor ??= _icon.color;
                _icon.color = _theme.Color(swatch.Value);
                _icon.enabled = true;
            }
            else if (_iconColor.HasValue)
            {
                _icon.color = _iconColor.Value;
            }
            else
            {
                return;
            }
            _icon.transform.localScale = Vector3.one * (swatch.HasValue ? SwatchScale : 1f);
        }

        public void OnSelect(BaseEventData eventData)
        {
            _isFocused = true;
            ShowFocus();
            Focused?.Invoke(this);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _isFocused = false;
            ShowFocus();
            Unfocused?.Invoke();
        }

        public void OnMove(AxisEventData eventData)
        {
            if (_increase != null && eventData.moveDir is MoveDirection.Left or MoveDirection.Right)
            {
                Stepped?.Invoke(this, eventData.moveDir == MoveDirection.Left ? -1 : 1);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _isHovered = true;
            ShowFocus();
            Hovered?.Invoke(this, true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            ShowFocus();
            Hovered?.Invoke(this, false);
        }

        // The click took the focus off the item; the keyboard should go on from here.
        private void StepByMouse(int delta)
        {
            var events = EventSystem.current;
            if (events != null)
            {
                events.SetSelectedGameObject(gameObject);
            }
            Stepped?.Invoke(this, delta);
        }

        private void ShowFocus()
        {
            if (_focus != null)
            {
                _focus.SetActive(_isHovered || _isFocused);
            }
        }

        private void BindFrame(ItemModel model)
        {
            if (_frame == null)
            {
                return;
            }
            var state = model.IsEmpty ? "_Empty" : model.IsSelected ? "_Selected" : model.IsLocked ? "_Locked" : "_Normal";
            _frame.SetSprite(_frameFamily + state);
            if (!_isOnCream)
            {
                _frame.SetColor(model.IsSelected ? ColorRole.Border : model.IsEmpty ? ColorRole.Background : ColorRole.Cell);
            }
        }

        private void BindMark(ItemMark mark)
        {
            if (_mark == null)
            {
                return;
            }
            _mark.gameObject.SetActive(mark != ItemMark.None);
            if (mark != ItemMark.None)
            {
                // The cross drawn for cream frames disappears on navy ones.
                _mark.SetSprite(mark == ItemMark.Missing && !_isCream ? "Badge_MissingNavy" : s_markSprites[(int)mark]);
                _mark.SetColor(ValueColor(mark));
            }
        }

        private void BindStars(int stars)
        {
            if (_starRow == null)
            {
                return;
            }
            _starRow.SetActive(stars >= 0);
            for (var i = 0; i < _stars.Length; i++)
            {
                _stars[i].SetSprite(i < stars ? "Star_Filled" : "Star_Empty");
                _stars[i].SetColor(i < stars ? ColorRole.Accent : ColorRole.Border);
            }
        }

        private ColorRole ValueColor(ItemMark mark)
        {
            return mark switch
            {
                ItemMark.Enough => _isCream ? ColorRole.InkEnough : ColorRole.Good,
                ItemMark.Missing => _isCream ? ColorRole.InkMissing : ColorRole.Danger,
                ItemMark.Warning or ItemMark.NeedsRepair => _isCream ? ColorRole.InkMissing : ColorRole.Warning,
                ItemMark.Locked => _isCream ? ColorRole.InkSecondary : ColorRole.Locked,
                _ => _isCream ? ColorRole.Ink : ColorRole.Text
            };
        }

        private static void SetColor(ThemedText label, ColorRole color)
        {
            if (label != null)
            {
                label.SetColor(color);
            }
        }

        private static void Set(ThemedText label, string text)
        {
            if (label != null)
            {
                label.SetOrHide(text);
            }
        }
    }
}
