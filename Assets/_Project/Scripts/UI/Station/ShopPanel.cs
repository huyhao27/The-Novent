using Novent.Core;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Shop;
using Novent.Gameplay.Shared.Storage;
using Novent.UI.Screens;

namespace Novent.UI.Station
{
    public sealed class ShopPanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new ShopPresenter(
                text, this, Services.Get<IShop>(), Services.Get<IStorage>(), Services.Get<IRequestChannel>());
        }
    }
}
