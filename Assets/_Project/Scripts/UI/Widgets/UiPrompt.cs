using Novent.Gameplay.Shared.Interaction;
using Novent.UI.Theme;
using UnityEngine;

namespace Novent.UI.Widgets
{
    /// <summary>Key cap, action, and either a hold ring or the reason it is blocked.</summary>
    public sealed class UiPrompt : MonoBehaviour
    {
        [SerializeField] private ThemedText _key;
        [SerializeField] private ThemedText _action;
        [SerializeField] private ThemedText _reason;
        [SerializeField] private UiGauge _ring;

        private string _kind;
        private string _targetId;
        private string _labelKey;
        private string _reasonKey;
        private bool _hasShown;

        public void Forget()
        {
            _hasShown = false;
        }

        /// <summary>Whether the option differs from the one shown, so texts are only built on a change.</summary>
        public bool IsNew(in InteractionOption option)
        {
            if (_hasShown && _kind == option.Kind && _targetId == option.TargetId
                && _labelKey == option.Label.Key && _reasonKey == option.Availability.Reason.Key)
            {
                return false;
            }
            _hasShown = true;
            _kind = option.Kind;
            _targetId = option.TargetId;
            _labelKey = option.Label.Key;
            _reasonKey = option.Availability.Reason.Key;
            return true;
        }

        public void Show(string key, string action, string reason, bool isHold)
        {
            var isBlocked = !string.IsNullOrEmpty(reason);
            _key.SetOrHide(key);
            _action.Set(action);
            _action.SetColor(isBlocked ? ColorRole.Locked : ColorRole.Text);
            _reason.SetOrHide(reason);
            _ring.SetVisible(isHold && !isBlocked);
        }

        public void SetProgress(float progress)
        {
            _ring.SetRatio(progress);
        }
    }
}
