using System;
using Novent.Core;
using Novent.Gameplay.Shared.Interaction;
using Novent.UI.Widgets;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>What each button would do here, over the head of the player, with the hold ring or the reason it cannot.</summary>
    public sealed class PromptPart : HudPart
    {
        [SerializeField] private RectTransform _area;
        [SerializeField] private RectTransform _stack;
        [SerializeField] private UiPrompt[] _prompts = Array.Empty<UiPrompt>();

        private IInteractions _interactions;

        internal RectTransform VisiblePrompt => _stack != null && _stack.gameObject.activeInHierarchy ? _stack : null;

        protected override void OnBegin()
        {
            _interactions = Services.Get<IInteractions>();
            foreach (var prompt in _prompts)
            {
                prompt.Forget();
            }
        }

        public override void Refresh(float deltaTime)
        {
            var actor = _interactions.Actor;
            var options = _interactions.Prompts;
            var count = actor == null ? 0 : Mathf.Min(options.Count, _prompts.Length);
            for (var i = 0; i < _prompts.Length; i++)
            {
                SetActive(_prompts[i], i < count);
                if (i < count)
                {
                    Show(_prompts[i], options[i]);
                }
            }
            SetActive(_stack, count > 0);
            if (count > 0 && ScreenAnchor.TryProject(_area, actor.Position, Settings.PromptHeight, out var position))
            {
                _stack.localPosition = ScreenAnchor.KeepInside(_area.rect, _stack.rect.size, _stack.pivot, position);
            }
        }

        private void Show(UiPrompt prompt, in InteractionOption option)
        {
            if (prompt.IsNew(option))
            {
                prompt.Show(
                    PromptText.IncludesKey(option) ? null : Text.Get("ui.key." + option.Button),
                    PromptText.Of(Text, option),
                    Text.Reason(option.Availability),
                    option.HoldSeconds > 0f);
            }
            var hold = _interactions.Hold;
            var isHeld = hold.HasValue && hold.Value.Option.Button == option.Button && hold.Value.Option.TargetId == option.TargetId;
            prompt.SetProgress(isHeld ? hold.Value.Progress : 0f);
        }
    }
}
