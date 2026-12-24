using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Hud
{
    /// <summary>One tool slot of the belt: icon, key number, cooldown, ammo.</summary>
    public sealed class BeltSlot : MonoBehaviour
    {
        [SerializeField] private UiTheme _theme;
        [SerializeField] private ThemedImage _frame;
        [SerializeField] private Image _icon;
        [SerializeField] private ThemedText _key;
        [SerializeField] private ThemedText _ammo;
        [SerializeField] private UiGauge _cooldown;

        [Tooltip("Size of the slot in use compared to the others.")]
        [SerializeField] private float _activeScale = 1.16f;

        private Shown<string> _toolId;
        private Shown<bool> _isActive;
        private Shown<int> _ammoLeft;

        public void Forget(int index)
        {
            _toolId.Forget();
            _isActive.Forget();
            _ammoLeft.Forget();
            _key.Set((index + 1).ToString());
        }

        public void Show(string toolId, bool isActive)
        {
            // Not short-circuited: both values must be remembered.
            if (!(_toolId.Changes(toolId) | _isActive.Changes(isActive)))
            {
                return;
            }
            var isEmpty = string.IsNullOrEmpty(toolId);
            var sprite = UiIcons.Find(_theme, toolId);
            _icon.sprite = sprite;
            _icon.enabled = sprite != null;
            _frame.SetSprite(isEmpty ? "SlotTool_Empty" : isActive ? "SlotTool_Held" : "SlotTool_Normal");
            _frame.SetColor(isActive ? ColorRole.Accent : isEmpty ? ColorRole.Background : ColorRole.Cell);
            transform.localScale = Vector3.one * (isActive ? _activeScale : 1f);
        }

        public void ShowUse(float cooldownRatio, int ammo, int capacity)
        {
            _cooldown.SetVisible(cooldownRatio > 0f);
            if (cooldownRatio > 0f)
            {
                _cooldown.SetRatio(cooldownRatio);
            }
            if (_ammoLeft.Changes(ammo))
            {
                _ammo.SetOrHide(ammo >= 0 ? ammo + "/" + capacity : null);
                _ammo.SetColor(ammo == 0 ? ColorRole.Danger : ColorRole.Text);
            }
        }
    }
}
