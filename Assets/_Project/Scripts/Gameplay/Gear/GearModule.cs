using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Gear.Interaction;
using Novent.Gameplay.Shared.Cameras;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Story;
using Novent.Gameplay.Shared.Simulation;
using UnityEngine;

namespace Novent.Gameplay.Gear
{
    /// <summary>
    /// Tools, Cargo and drops. IFlyers and ICreatures are read when a trip begins, not required here:
    /// those modules may need IGear themselves.
    /// </summary>
    [Serializable]
    public sealed class GearModule : IGameModule
    {
        private static readonly Type[] s_required =
        {
            typeof(IContentDatabase), typeof(IRequestChannel), typeof(INetSession), typeof(ISimulation),
            typeof(IPlayerCommands), typeof(IInteractions), typeof(IEquipment), typeof(IExpedition)
        };

        [SerializeField] private GearConfig _config;

        [NonSerialized] private GearSystem _gear;
        [NonSerialized] private IInteractionProvider[] _providers;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var content = Services.Get<IContentDatabase>();
            var requests = Services.Get<IRequestChannel>();
            _gear = new GearSystem(
                content,
                requests,
                Services.Get<IEquipment>(),
                Services.Get<IPlayerCommands>(),
                () => Services.Get<INetSession>(),
                () => Services.Get<IFlyers>(),
                () => Services.Get<ICreatures>(),
                _config != null ? _config.Settings : new GearSettings(),
                IsOnScreen,
                scene => Services.TryGet<IStory>(out var story) && PracticeBuoy.IsWanted(story)
                    ? PracticeBuoy.Spot(scene) : null);
            Services.Register<IGear>(_gear);
            Services.Register<IGearAuthority>(_gear);
            Services.Get<ISimulation>().Add(_gear);
            Services.Get<IExpedition>().AddParticipant(_gear);

            _providers = new IInteractionProvider[]
            {
                new LootInteractions(_gear, requests),
                new HandCaptureInteraction(_gear, content, requests),
                new BottleInteraction(_gear, content, requests)
            };
            var interactions = Services.Get<IInteractions>();
            foreach (var provider in _providers)
            {
                interactions.AddProvider(provider);
            }
        }

        // No camera (tests, a server without a picture): nothing is off screen.
        private static bool IsOnScreen(Vector2 position)
        {
            if (!Services.TryGet<ICameraRig>(out var rig))
            {
                return true;
            }
            var offset = IsoView.ToScreen(position - rig.NormalFocus);
            var half = rig.NormalHalfView;
            return Mathf.Abs(offset.x) <= half.x && Mathf.Abs(offset.y) <= half.y;
        }

        public void Uninstall()
        {
            if (_gear == null)
            {
                return;
            }
            if (_providers != null && Services.TryGet<IInteractions>(out var interactions))
            {
                foreach (var provider in _providers)
                {
                    interactions.RemoveProvider(provider);
                }
            }
            if (Services.TryGet<IExpedition>(out var expedition))
            {
                expedition.RemoveParticipant(_gear);
            }
            if (Services.TryGet<ISimulation>(out var simulation))
            {
                simulation.Remove(_gear);
            }
            Services.Unregister<IGearAuthority>();
            Services.Unregister<IGear>();
            _gear.Dispose();
            _gear = null;
            _providers = null;
        }
    }
}
