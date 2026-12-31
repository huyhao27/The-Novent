using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.StationViews;
using Novent.Tests.Gameplay.Chapter;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.StationViews
{
    public sealed class StationInteractionsTests
    {
        [Test]
        public void AirlockPump_HasASeparatePointAndStopsOutsideReach()
        {
            using var rig = new ChapterRig();
            rig.Depart();
            rig.RunOutOfOxygen();
            var plan = new StationPlan(new StationLayoutSettings());
            var point = plan.Spawn(StationSpawn.Airlock).Position;
            var actor = new FakeFlyer(PlayerId.Local) { Position = point };
            var provider = new StationInteractions(plan, rig.Station, rig.Expedition, rig.Requests, point);
            var options = new List<InteractionOption>();

            provider.Collect(actor, options);
            var pump = options.Find(option => provider.OwnsProgress(option));
            Assert.That(pump.HoldSeconds, Is.EqualTo(2f));
            provider.BeginHold(actor, pump);
            rig.Expedition.Step(0.5f);

            actor.Position = Vector2.zero;
            options.Clear();
            provider.Collect(actor, options);
            Assert.That(options.Exists(option => provider.OwnsProgress(option)), Is.False);
            Assert.That(provider.CanContinue(actor, pump), Is.False);
            provider.EndHold(actor, pump);
            rig.Expedition.Step(0.5f);

            Assert.That(provider.ReadProgress(actor, pump), Is.EqualTo(0.25f));
        }
    }
}
