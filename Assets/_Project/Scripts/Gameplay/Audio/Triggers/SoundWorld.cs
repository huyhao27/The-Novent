using Novent.Core;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Story;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Audio
{
    /// <summary>
    /// The game as the sound triggers see it. Everything is optional: a feature that is switched off is
    /// simply never heard.
    /// </summary>
    public sealed class SoundWorld
    {
        public const float HearingRange = 14f;
        public INetSession Session { get; set; }

        public ISceneFlow Flow { get; set; }

        public ISimulation Simulation { get; set; }

        public IExpedition Expedition { get; set; }

        public IFlyers Flyers { get; set; }

        public ITripMap Map { get; set; }

        public ICreatures Creatures { get; set; }

        public IGear Gear { get; set; }

        public ITrade Trade { get; set; }

        public IInteractions Interactions { get; set; }

        public IStation Station { get; set; }

        public IStorage Storage { get; set; }
        public IRescuePods Pods { get; set; }
        public IRemoteWalkers RemoteWalkers { get; set; }
        public IHazards Hazards { get; set; }
        public IPlayerCommands Commands { get; set; }
        public IVipTrade VipTrade { get; set; }
        public IStory Story { get; set; }
        public RoundDoor RoundDoor { get; set; }

        public PlayerId LocalPlayer => Session != null ? Session.LocalPlayer : PlayerId.Local;

        public string Place => Flow?.Current switch
        {
            GameScene.Station => nameof(GameScene.Station),
            GameScene.Port => nameof(GameScene.Port),
            _ => null
        };

        public bool IsPaused => Simulation != null && Simulation.IsPausedForAudio;

        /// <summary>In a world, not in the main menu.</summary>
        public bool IsInGame => Flow != null && Flow.Current.HasValue && Flow.Current.Value != GameScene.MainMenu;

        public bool IsOut => IsInGame && Expedition?.Current != null;

        /// <summary>Null when the local player is not flying.</summary>
        public IFlyer Flyer => IsOut ? Flyers?.Local : null;

        public bool IsFlying => Flyer != null && Map?.Current != null;

        /// <summary>Null when the port is closed.</summary>
        public ITradeSession Port => IsInGame && !IsOut ? Trade?.Session : null;

        /// <summary>Services come and go with modules and sessions, so they are looked up again each frame.</summary>
        public void Refresh()
        {
            Session = Find<INetSession>();
            Flow = Find<ISceneFlow>();
            Simulation = Find<ISimulation>();
            Expedition = Find<IExpedition>();
            Flyers = Find<IFlyers>();
            Map = Find<ITripMap>();
            Creatures = Find<ICreatures>();
            Gear = Find<IGear>();
            Trade = Find<ITrade>();
            Interactions = Find<IInteractions>();
            Station = Find<IStation>();
            Storage = Find<IStorage>();
            Pods = Find<IRescuePods>();
            RemoteWalkers = Find<IRemoteWalkers>();
            Hazards = Find<IHazards>();
            Commands = Find<IPlayerCommands>();
            VipTrade = Find<IVipTrade>();
            Story = Find<IStory>();
            RoundDoor = Find<RoundDoor>();
        }

        private static T Find<T>() where T : class
        {
            return Services.TryGet(out T service) ? service : null;
        }
    }
}
