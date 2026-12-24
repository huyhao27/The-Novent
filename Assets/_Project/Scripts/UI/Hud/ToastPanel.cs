using System;
using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.UI.Screens;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>Short messages over everything. Open for as long as the scene lives.</summary>
    public sealed class ToastPanel : Panel
    {
        [SerializeField] private HudConfig _config;
        [SerializeField] private UiToast[] _toasts = Array.Empty<UiToast>();

        private NoticeQueue _queue;
        private UiText _text;

        private void Update()
        {
            if (IsOpen && _queue.Tick(Time.unscaledDeltaTime))
            {
                Draw();
            }
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        protected override void OnOpened()
        {
            var settings = HudConfig.Of(_config);
            _text ??= new UiText(Services.Get<IGameText>());
            _queue ??= new NoticeQueue(Mathf.Min(settings.MaxToasts, _toasts.Length), settings.ToastSeconds);
            EventBus<NoticePostedEvent>.Subscribe(HandleNotice);
            EventBus<ItemCraftedEvent>.Subscribe(HandleCrafted);
            EventBus<RoomRepairedEvent>.Subscribe(HandleRepaired);
            EventBus<BeaconFoundEvent>.Subscribe(HandleBeacon);
            Draw();
        }

        protected override void OnClosed()
        {
            Unsubscribe();
            _queue.Clear();
        }

        private void Unsubscribe()
        {
            EventBus<NoticePostedEvent>.Unsubscribe(HandleNotice);
            EventBus<ItemCraftedEvent>.Unsubscribe(HandleCrafted);
            EventBus<RoomRepairedEvent>.Unsubscribe(HandleRepaired);
            EventBus<BeaconFoundEvent>.Unsubscribe(HandleBeacon);
        }

        private void Add(string text, NoticeKind kind)
        {
            _queue.Add(text, kind);
            Draw();
        }

        private void Draw()
        {
            for (var i = 0; i < _toasts.Length; i++)
            {
                if (i >= _queue.Items.Count)
                {
                    _toasts[i].Hide();
                    continue;
                }
                var notice = _queue.Items[i];
                _toasts[i].Show(notice.Text, null, BadgeOf(notice.Kind), ColorOf(notice.Kind));
            }
        }

        private static string BadgeOf(NoticeKind kind)
        {
            return kind switch
            {
                NoticeKind.Good => "Badge_Enough",
                NoticeKind.Warning => "Badge_Warning",
                _ => null
            };
        }

        private static ColorRole ColorOf(NoticeKind kind)
        {
            return kind == NoticeKind.Warning ? ColorRole.Warning : ColorRole.Text;
        }

        private void HandleNotice(NoticePostedEvent e)
        {
            Add(_text.Get(e.Text), e.Kind);
        }

        private void HandleCrafted(ItemCraftedEvent e)
        {
            Add(_text.Get("ui.toast.crafted", _text.Name(e.OutputId), e.Count), NoticeKind.Good);
        }

        private void HandleRepaired(RoomRepairedEvent e)
        {
            Add(_text.Get("ui.toast.repaired", _text.Room(e.RoomId)), NoticeKind.Good);
        }

        private void HandleBeacon(BeaconFoundEvent e)
        {
            Add(_text.Get("ui.toast.beacon"), NoticeKind.Good);
        }
    }
}
