using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using UnityEngine;

namespace Novent.UI.Screens
{
    /// <summary>
    /// A panel drawn from a ScreenModel. Subclasses only create their presenter; opening, refreshing
    /// when the game changes, focus and Back are the same for every such screen.
    /// </summary>
    [RequireComponent(typeof(ScreenView))]
    public abstract class ScreenPanel : Panel, IScreenHost
    {
        private ScreenView _view;
        private ScreenPresenter _presenter;
        private bool _isDirty;
        private bool _canClose = true;

        protected override GameObject DefaultSelection => View.DefaultSelection;

        private ScreenView View
        {
            get
            {
                if (_view == null)
                {
                    _view = GetComponent<ScreenView>();
                }
                return _view;
            }
        }

        void IScreenHost.Close()
        {
            Panels.Close(this);
        }

        void IScreenHost.Open(ScreenId screen)
        {
            ScreenOpener.Open(Panels, screen);
        }

        void IScreenHost.Confirm(ConfirmModel question)
        {
            Panels.Open<ConfirmPanel>(panel => panel.Ask(question));
        }

        void IScreenHost.Notify(TextRef text)
        {
            EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(text, NoticeKind.Good));
        }

        void IScreenHost.Refresh()
        {
            _isDirty = true;
        }

        protected abstract ScreenPresenter CreatePresenter(UiText text);

        protected virtual void Render(ScreenModel model)
        {
            View.Bind(model);
        }

        protected static PlayerId LocalPlayer()
        {
            return Services.Get<INetSession>().LocalPlayer;
        }

        protected override void OnOpened()
        {
            if (_presenter == null)
            {
                _presenter = CreatePresenter(new UiText(Services.Get<IGameText>()));
                View.Connect(_presenter, this);
            }
            Subscribe();
            _presenter.Reset();
            Rebuild();
        }

        protected override void OnClosed()
        {
            Unsubscribe();
        }

        protected override bool OnBack()
        {
            if (_presenter.Back())
            {
                _isDirty = true;
                return true;
            }
            return !_canClose;
        }

        protected virtual void OnDestroy()
        {
            Unsubscribe();
        }

        // Several events often arrive in one frame (repair = storage + room + story): rebuild once.
        private void LateUpdate()
        {
            if (_isDirty && IsOpen)
            {
                Rebuild();
            }
        }

        protected void Rebuild()
        {
            _isDirty = false;
            var model = _presenter.Build();
            _canClose = model.CanClose;
            Render(model);
            KeepFocus();
        }

        // Any of these can change a list, a reason or a button; menus are open rarely and briefly, so
        // rebuilding on all of them is cheaper than keeping a list per screen correct.
        private void Subscribe()
        {
            EventBus<StationStateChangedEvent>.Subscribe(HandleStationState);
            EventBus<TradePreparationChangedEvent>.Subscribe(HandleTradePreparation);
            EventBus<StorageChangedEvent>.Subscribe(HandleStorage);
            EventBus<EquipmentChangedEvent>.Subscribe(HandleEquipment);
            EventBus<StoryChangedEvent>.Subscribe(HandleStory);
            EventBus<DayPhaseChangedEvent>.Subscribe(HandlePhase);
            EventBus<RoomRepairedEvent>.Subscribe(HandleRoom);
            EventBus<LootCollectedEvent>.Subscribe(HandleLoot);
            EventBus<TripEndedEvent>.Subscribe(HandleTrip);
        }

        private void Unsubscribe()
        {
            EventBus<StationStateChangedEvent>.Unsubscribe(HandleStationState);
            EventBus<TradePreparationChangedEvent>.Unsubscribe(HandleTradePreparation);
            EventBus<StorageChangedEvent>.Unsubscribe(HandleStorage);
            EventBus<EquipmentChangedEvent>.Unsubscribe(HandleEquipment);
            EventBus<StoryChangedEvent>.Unsubscribe(HandleStory);
            EventBus<DayPhaseChangedEvent>.Unsubscribe(HandlePhase);
            EventBus<RoomRepairedEvent>.Unsubscribe(HandleRoom);
            EventBus<LootCollectedEvent>.Unsubscribe(HandleLoot);
            EventBus<TripEndedEvent>.Unsubscribe(HandleTrip);
        }

        private void HandleTradePreparation(TradePreparationChangedEvent e) => _isDirty = true;

        private void HandleStationState(StationStateChangedEvent e) => _isDirty = true;

        private void HandleStorage(StorageChangedEvent e)
        {
            _isDirty = true;
        }

        private void HandleEquipment(EquipmentChangedEvent e)
        {
            _isDirty = true;
        }

        private void HandleStory(StoryChangedEvent e)
        {
            _isDirty = true;
        }

        private void HandlePhase(DayPhaseChangedEvent e)
        {
            _isDirty = true;
        }

        private void HandleRoom(RoomRepairedEvent e)
        {
            _isDirty = true;
        }

        private void HandleLoot(LootCollectedEvent e)
        {
            _isDirty = true;
        }

        private void HandleTrip(TripEndedEvent e)
        {
            _isDirty = true;
        }
    }
}
