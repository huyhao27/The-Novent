using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Storage;

namespace Novent.Tests.Gameplay.Gear.Fakes
{
    /// <summary>The host's side of creatures, cut down to what tools ask of it.</summary>
    public sealed class FakeCreatures : ICreatures
    {
        private readonly List<ICreature> _active = new();

        public FakeCreatures(IRequestChannel requests)
        {
            requests.Register<DamageCreatureRequest>(HandleDamage);
            requests.Register<HoldCreatureRequest>((_, request) => Holds.Add(request));
            requests.Register<StunCreatureRequest>((_, request) => Stuns.Add(request));
            requests.Register<CaptureCreatureRequest>(HandleCapture);
        }

        public IReadOnlyList<ICreature> Active => _active;
        public IBoss Boss => null;
        public List<DamageCreatureRequest> Hits { get; } = new();
        public List<HoldCreatureRequest> Holds { get; } = new();
        public List<StunCreatureRequest> Stuns { get; } = new();
        public List<string> Captured { get; } = new();

        public FakeCreature Add(FakeCreature creature)
        {
            _active.Add(creature);
            return creature;
        }

        public bool TryGet(string id, out ICreature creature)
        {
            creature = _active.Find(candidate => candidate.Id == id);
            return creature != null;
        }

        private void HandleDamage(PlayerId sender, DamageCreatureRequest request)
        {
            Hits.Add(request);
            if (!TryGet(request.CreatureId, out var target) || !target.IsTargetable)
            {
                return;
            }
            var creature = (FakeCreature)target;
            creature.Hp -= request.Amount;
            if (creature.Hp > 0f)
            {
                return;
            }
            creature.Hp = 0f;
            _active.Remove(creature);
            EventBus<CreatureDiedEvent>.Publish(
                new CreatureDiedEvent(creature.Id, SpecimenOf(creature, false), creature.Position));
        }

        private void HandleCapture(PlayerId sender, CaptureCreatureRequest request)
        {
            Captured.Add(request.CreatureId);
            if (TryGet(request.CreatureId, out var creature))
            {
                _active.Remove(creature);
                EventBus<CreatureCapturedEvent>.Publish(
                    new CreatureCapturedEvent(sender, creature.Id, SpecimenOf(creature, true), creature.Position));
            }
        }

        private static Specimen SpecimenOf(ICreature creature, bool isLive)
        {
            return new Specimen
            {
                Id = "specimen:" + creature.Id,
                SpeciesId = creature.SpeciesId,
                WeightGrams = creature.WeightGrams,
                IsLive = isLive,
                Stars = isLive ? 3 : 0
            };
        }
    }
}
