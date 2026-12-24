using Novent.Core;
using Novent.Gameplay.Shared.Common;
using Novent.UI.Screens;
using Novent.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Novent.UI.Menu
{
    /// <summary>Join a friend by room code or IP address.</summary>
    public sealed class JoinWorldPanel : Panel
    {
        [SerializeField] private TMP_InputField _target;
        [SerializeField] private ThemedText _error;
        [SerializeField] private Button _join;
        [SerializeField] private Button _back;

        private UiText _text;
        private WorldStarter _starter;

        private void Awake()
        {
            _target.onValueChanged.AddListener(_ => ShowProblem());
            _join.onClick.AddListener(Join);
            _back.onClick.AddListener(() => Panels.Close(this));
        }

        protected override void OnOpened()
        {
            _text ??= new UiText(Services.Get<IGameText>());
            _starter ??= Services.Get<WorldStarter>();
            ShowProblem();
        }

        private void ShowProblem()
        {
            var isReadable = JoinTarget.TryRead(_target.text, out _);
            _join.interactable = isReadable;
            _error.SetOrHide(isReadable || _target.text.Length == 0 || _text == null ? null : _text.Get("ui.join.unreadable"));
        }

        private void Join()
        {
            if (!JoinTarget.TryRead(_target.text, out var target))
            {
                return;
            }
            if (target.IsAddress)
            {
                _starter.JoinAddress(target.Address, target.Port);
            }
            else
            {
                _starter.JoinCode(target.Code);
            }
            Panels.Open<LoadingPanel>();
        }
    }
}
