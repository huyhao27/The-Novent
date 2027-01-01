using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Simulation;

namespace Novent.Tests.Gameplay.Gear.Fakes
{
    /// <summary>The three registries a module plugs into, counting who is still plugged in.</summary>
    public sealed class FakeHost : ISimulation, IExpedition, IInteractions
    {
        public List<ISimulationSystem> Systems { get; } = new();
        public List<ITripParticipant> Participants { get; } = new();
        public List<IInteractionProvider> Providers { get; } = new();

        public float StepSeconds => GearRig.DeltaTime;
        public long Tick => 0;
        public float InterpolationAlpha => 0f;
        public bool IsPaused => false;
        public TripContext Current => null;
        public float Elapsed => 0f;
        public TripResult LastResult => null;
        public IReadOnlyList<InteractionOption> Prompts => Array.Empty<InteractionOption>();
        public InteractionHold? Hold => null;
        public IInteractionActor Actor => null;

        public void SetPaused(object token, bool isPaused, bool affectsAudio = true)
        {
        }

        public void Add(ISimulationSystem system) => Systems.Add(system);
        public void Remove(ISimulationSystem system) => Systems.Remove(system);

        public void StepOnce()
        {
        }

        public bool IsHome(PlayerId player) => false;

        public Verdict CheckDepart() => Verdict.Ok;
        public void AddParticipant(ITripParticipant participant) => Participants.Add(participant);
        public void RemoveParticipant(ITripParticipant participant) => Participants.Remove(participant);

        public void SetActor(IInteractionActor actor)
        {
        }

        public void AddProvider(IInteractionProvider provider) => Providers.Add(provider);
        public void RemoveProvider(IInteractionProvider provider) => Providers.Remove(provider);

        public void Interrupt(InteractionInterrupts cause)
        {
        }

        public void Cancel()
        {
        }
    }
}
