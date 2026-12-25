using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Visuals;
using Novent.Gameplay.Shared.Worlds;
using Novent.UI.Hints;
using Novent.UI.Map;
using Novent.UI.Menu;
using UnityEngine;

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

        [NonSerialized] private UiSettings _settings;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            _settings = new UiSettings(Services.Get<LocalSaves>().Settings);
            _settings.Changed += ApplyVolume;
            ApplyVolume();
            Services.Register(_settings);
            Services.Register<ICharacterChoice>(_settings);
            Services.Register<IViewComfort>(_settings);
            Services.Register<IHoldMode>(_settings);
            Services.Register(new WorldSummaries(Services.Get<ISaveStore>(), Services.Get<SaveService>()));
            Services.Register(new UiInbox());
            Services.Register(new MapMemory());
            Services.Register(new HintMemory(Services.Get<LocalSaves>().Settings));
            Services.Register(new WorldStarter(
                Services.Get<IWorldLibrary>(), Services.Get<ISessionLauncher>(), Services.Get<ISceneFlow>()));
        }

        public void Uninstall()
        {
            if (_settings != null)
            {
                _settings.Changed -= ApplyVolume;
                _settings = null;
            }
            if (Services.TryGet(out UiInbox inbox))
            {
                inbox.Dispose();
            }
            if (Services.TryGet(out MapMemory map))
            {
                map.Dispose();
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
            Services.Unregister<IHoldMode>();
            Services.Unregister<IViewComfort>();
            Services.Unregister<ICharacterChoice>();
            Services.Unregister<UiSettings>();
            Services.Unregister<UiInbox>();
            Services.Unregister<MapMemory>();
            Services.Unregister<HintMemory>();
            Services.Unregister<WorldStarter>();
        }

        private void ApplyVolume()
        {
            AudioListener.volume = _settings.Volume / (float)UiSettings.MaxVolume;
        }
    }
}
