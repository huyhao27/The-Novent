using System.Collections.Generic;
using NUnit.Framework;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Content;
using Novent.Gameplay.Gear;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Simulation;
using Novent.Tests.Gameplay.Content;
using Novent.Tests.Gameplay.Gear.Fakes;

namespace Novent.Tests.Gameplay.Gear
{
    public class GearModuleTests
    {
        [TearDown]
        public void TearDown()
        {
            Services.Unregister<IContentDatabase>();
            Services.Unregister<IRequestChannel>();
            Services.Unregister<INetSession>();
            Services.Unregister<ISimulation>();
            Services.Unregister<IExpedition>();
            Services.Unregister<IInteractions>();
            Services.Unregister<IPlayerCommands>();
            Services.Unregister<IEquipment>();
            EventBusRegistry.ClearAll();
        }

        [Test]
        public void InstallThenUninstall_LeavesNothingBehind()
        {
            EventBusRegistry.ClearAll();
            var host = new FakeHost();
            Services.Register<IContentDatabase>(GearRig.Content);
            Services.Register<IRequestChannel>(new RequestChannel(() => PlayerId.Local));
            Services.Register<INetSession>(new OfflineSession(1));
            Services.Register<ISimulation>(host);
            Services.Register<IExpedition>(host);
            Services.Register<IInteractions>(host);
            Services.Register<IPlayerCommands>(new FakeCommands());
            Services.Register<IEquipment>(new FakeEquipment());
            var module = new GearModule();

            // Twice: a handler or subscription left over would throw or double up.
            for (var i = 0; i < 2; i++)
            {
                module.Install();
                Assert.That(Services.Get<IGear>().Cargo, Is.Null);
                Assert.That(host.Systems, Has.Count.EqualTo(1));
                Assert.That(host.Participants, Has.Count.EqualTo(1));
                Assert.That(host.Providers, Has.Count.EqualTo(3));

                module.Uninstall();
                Assert.That(Services.TryGet<IGear>(out _), Is.False);
                Assert.That(host.Systems, Is.Empty);
                Assert.That(host.Participants, Is.Empty);
                Assert.That(host.Providers, Is.Empty);
                Assert.That(EventBus<NodeTakenEvent>.SubscriberCount, Is.Zero);
                Assert.That(EventBus<EquipmentChangedEvent>.SubscriberCount, Is.Zero);
            }
        }

        [Test]
        public void Reasons_AllHaveText()
        {
            var text = new GameText(new Dictionary<string, string>(ProjectContent.Read("Text", "gear.csv"))
            {
                ["tools"] = "Key,Text\ntool.TOL-606,Salvage Cutter"
            });
            var reasons = new[]
            {
                GearText.NotCapturable, GearText.NotWeakEnough, GearText.HeldByOther, GearText.Shielded,
                GearText.StasisImmune, GearText.NoEffect, GearText.NoAmmo, GearText.CargoFull, GearText.BottleLimit,
                GearText.NeedTetherLevel(2), GearText.NeedTool("TOL-606", 1)
            };

            foreach (var reason in reasons)
            {
                Assert.That(text.Has(reason.Reason.Key), Is.True, reason.Reason.Key);
            }
            Assert.That(text.Get(GearText.NeedTool("TOL-606", 2).Reason), Is.EqualTo("Cần Salvage Cutter bậc 2"));
        }
    }
}
