using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Input;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Storage;
using Novent.UI.Menu;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class AirlockPanel : ScreenPanel
    {
        private AirlockPresenter _airlock;

        public override bool PausesGame => base.PausesGame && !(_airlock?.IsPumping ?? false);

        protected override void OnOpened()
        {
            base.OnOpened();
            EventBus<StationOxygenChangedEvent>.Subscribe(HandleOxygenChanged);
        }

        protected override void OnClosed()
        {
            EventBus<StationOxygenChangedEvent>.Unsubscribe(HandleOxygenChanged);
            _airlock?.CancelDeparture();
            base.OnClosed();
        }

        protected override void OnDestroy()
        {
            EventBus<StationOxygenChangedEvent>.Unsubscribe(HandleOxygenChanged);
            _airlock?.CancelDeparture();
            base.OnDestroy();
        }

        private void Update()
        {
            if (IsOpen && Panels.Top != this)
            {
                _airlock.CancelDeparture();
            }
        }

        private void HandleOxygenChanged(StationOxygenChangedEvent e) => ((IScreenHost)this).Refresh();

        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            _airlock = new AirlockPresenter(
                text,
                this,
                Services.Get<IEquipment>(),
                Services.Get<IStorage>(),
                Services.Get<IDayCycle>(),
                Services.Get<IExpedition>(),
                Services.Get<IRequestChannel>(),
                LocalPlayer,
                () => Services.TryGet(out UiSettings settings) ? settings.LocalCharacterId : null,
                Services.Get<IStationOxygen>(),
                () => Services.TryGet(out IHoldMode mode) && mode.IsTapToHold,
                () => Services.Get<INetSession>().Players);
            return _airlock;
        }
    }
}
