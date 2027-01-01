using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Save;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Trade;
using Novent.Gameplay.Shared.Worlds;

namespace Novent.Gameplay.Story
{
    /// <summary>Registers the chapter's story: milestones, flags, dialogue queue, objective and station hint.</summary>
    [Serializable]
    public sealed class StoryModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(IContentDatabase), typeof(IRequestChannel), typeof(SaveService), typeof(IStorage), typeof(IMaterialPlanner)
        };

        [NonSerialized] private StoryService _story;
        [NonSerialized] private StoryTriggers _triggers;
        [NonSerialized] private WorldSection<StorySaveData> _section;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var content = Services.Get<IContentDatabase>();
            var facts = new StoryFacts(
                content,
                Services.Get<IStorage>(),
                Services.Get<IMaterialPlanner>(),
                Find<IStation>,
                Find<IEquipment>,
                Find<IDayCycle>,
                Find<IExpedition>,
                Find<IGear>);
            _story = new StoryService(content, Services.Get<IRequestChannel>(), facts, Services.Get<INetSession>,
                () => Find<ITrade>()?.Session != null,
                player => Find<IExpedition>() is not { } trip || trip.Current == null || trip.IsHome(player));
            _story.VipTrade = Find<IVipTrade>;
            _triggers = new StoryTriggers(content, _story, facts, () => Services.Get<INetSession>());
            _section = new WorldSection<StorySaveData>(
                Services.Get<SaveService>(), StorySaveData.Key, _story.Capture, _story.Restore);
            Services.Register<IStory>(_story);
            Services.Register<IStoryAuthority>(_story);
            Services.Register<IStationGuide>(_story);
            Services.Register<ISyncedStory>(_story);
            Services.Register<ISmallTalk>(new SmallTalk(_story, facts));
        }

        public void Uninstall()
        {
            Services.Unregister<ISmallTalk>();
            Services.Unregister<ISyncedStory>();
            Services.Unregister<IStationGuide>();
            Services.Unregister<IStoryAuthority>();
            Services.Unregister<IStory>();
            _section?.Dispose();
            _section = null;
            _triggers?.Dispose();
            _triggers = null;
            _story?.Dispose();
            _story = null;
        }

        private static T Find<T>() where T : class
        {
            return Services.TryGet<T>(out var service) ? service : null;
        }
    }
}
