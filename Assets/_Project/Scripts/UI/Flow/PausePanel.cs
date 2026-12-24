using Novent.Core;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Screens;

namespace Novent.UI.Flow
{
    public sealed class PausePanel : ScreenPanel
    {
        protected override ScreenPresenter CreatePresenter(UiText text)
        {
            return new PausePresenter(
                text,
                this,
                Services.Get<IExpedition>(),
                Services.Get<ITrade>(),
                Services.Get<IGear>(),
                Services.Get<IWorldLibrary>(),
                Services.Get<ISceneFlow>(),
                Services.Get<IRequestChannel>(),
                () => Services.Get<INetSession>());
        }
    }
}
