using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;

namespace Novent.Gameplay.Hazards
{
    /// <summary>Registers IHazards and joins trips and the simulation.</summary>
    [Serializable]
    public sealed class HazardsModule : IGameModule
    {
        // IFlyers is looked up at trip start: the player module reads IHazards in turn.
        private static readonly Type[] s_required = { typeof(IContentFiles), typeof(ISimulation), typeof(IExpedition) };

        [NonSerialized] private HazardField _field;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            var simulation = Services.Get<ISimulation>();
            var profiles = new HazardProfileReader(Services.Get<IContentFiles>().Map(HazardProfileReader.MapFile)).Read();
            _field = new HazardField(profiles, simulation.StepSeconds, Services.Get<IFlyers>);
            Services.Register<IHazards>(_field);
            Services.Get<IExpedition>().AddParticipant(_field);
            simulation.Add(_field);
        }

        public void Uninstall()
        {
            if (_field == null)
            {
                return;
            }
            if (Services.TryGet<ISimulation>(out var simulation))
            {
                simulation.Remove(_field);
            }
            if (Services.TryGet<IExpedition>(out var expedition))
            {
                expedition.RemoveParticipant(_field);
            }
            Services.Unregister<IHazards>();
            _field = null;
        }
    }
}
