using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.UI.Screens;

namespace Novent.UI.Trips
{
    /// <summary>Time keeps running while this is open: sorting the bag costs Oxy.</summary>
    public sealed class CargoPanel : ScreenPanel
    {
        private IGear _gear;
        private int _shownGrams = -1;

        // Dropping announces nothing; the weight says it all.
        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }
            _gear ??= Services.Get<IGear>();
            var grams = _gear.Cargo?.UsedGrams ?? 0;
            if (grams != _shownGrams)
            {
                _shownGrams = grams;
                ((IScreenHost)this).Refresh();
            }
        }

        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new CargoPresenter(
                text,
                this,
                Services.Get<IGear>(),
                Services.Get<IExpedition>(),
                Services.Get<IFlyers>(),
                Services.Get<IStation>(),
                Services.Get<IStorage>(),
                Services.Get<IContentDatabase>(),
                Services.Get<IRequestChannel>());
        }
    }
}
