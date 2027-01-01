using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Audio;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Hints;
using Novent.UI.Map;
using Novent.UI.Menu;

using Novent.Gameplay.Shared.Map;

namespace Novent.UI.Flow
{
    /// <summary>UI services that outlive a scene: preferences, unread reports, starting a world.</summary>
    [Serializable]
    public sealed class UiModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(LocalSaves), typeof(ISaveStore), typeof(SaveService), typeof(IWorldLibrary), typeof(ISessionLauncher), typeof(ISceneFlow)
        };

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var settings = new UiSettings(Services.Get<LocalSaves>().Settings);
            Services.Register(settings);
            Services.Register<ICharacterChoice>(settings);
            Services.Register<IViewComfort>(settings);
            Services.Register<IHoldMode>(settings);
            Services.Register<IAudioLevels>(settings);
            Services.Register(new WorldSummaries(Services.Get<ISaveStore>(), Services.Get<SaveService>()));
            Services.Register(new UiInbox());
            Services.Register(new MapMemory(
                () => Services.Get<ITripMap>().Seen,
                () => Services.TryGet<IMapFog>(out var fog) ? fog.Areas : null));
            Services.Register(new HintMemory(Services.Get<LocalSaves>().Settings));
            Services.Register(new WorldStarter(
                Services.Get<IWorldLibrary>(), Services.Get<ISessionLauncher>(), Services.Get<ISceneFlow>()));
        }

        public void Uninstall()
        {
            if (Services.TryGet(out UiInbox inbox))
            {
                inbox.Dispose();
            }
            if (Services.TryGet(out WorldStarter starter))
            {
                starter.Dispose();
            }
            if (Services.TryGet(out WorldSummaries summaries))
            {
                summaries.Dispose();
            }
            Services.Unregister<WorldSummaries>();
            Services.Unregister<IAudioLevels>();
            Services.Unregister<IHoldMode>();
            Services.Unregister<IViewComfort>();
            Services.Unregister<ICharacterChoice>();
            Services.Unregister<UiSettings>();
            Services.Unregister<UiInbox>();
            Services.Unregister<MapMemory>();
            Services.Unregister<HintMemory>();
            Services.Unregister<WorldStarter>();
        }
    }
}
