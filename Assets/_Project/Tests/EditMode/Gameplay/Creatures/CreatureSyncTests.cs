using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Creatures;
using Novent.Tests.Gameplay.Gear.Fakes;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    public class CreatureSyncTests
    {
        private static readonly PlayerId s_guest = new(1);

        private CreatureTestWorld _host;
        private CreatureTestWorld _guest;
        private List<CreatureHitEvent> _hits;

        [SetUp]
        public void SetUp()
        {
            _host = new CreatureTestWorld(isExact: true);
            _guest = new CreatureTestWorld(isExact: true) { Session = new GuestSession() };
            _hits = new List<CreatureHitEvent>();
            EventBus<CreatureHitEvent>.Subscribe(Remember);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus<CreatureHitEvent>.Unsubscribe(Remember);
            _host.Dispose();
            _guest.Dispose();
        }

        [Test]
        public void Client_ShowsTheHostsCreatures_AndTakesItsOwnBlows()
        {
            // The host's flyer is far off; the eel goes for the guest.
            _host.AddPlayer(5f, 35f);
            var onHost = new FakeFlyer(1, new UnityEngine.Vector2(24f, 20f));
            _host.Flyers.List.Add(onHost);
            var own = new FakeFlyer(1, new UnityEngine.Vector2(24f, 20f));
            _guest.Flyers.List.Add(own);
            var scene = CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G05", 20f, 20f, 1));
            _host.StartTrip(scene);
            _guest.StartTrip(scene);
            _host.Place(0, 20f, 20f, 0f);
            Assert.That(_guest.System.Active, Is.Empty);

            Send();
            Assert.That(_guest.System.Active[0].Id, Is.EqualTo("S:0"));
            Assert.That(_guest.System.Active[0].Position, Is.EqualTo(_host.Animal(0).Position));

            for (var i = 0; i < 500 && _host.Animal(0).Mood != CreatureMood.Recovering; i++)
            {
                _host.Step();
            }

            Send();
            Send();

            Assert.That(own.Hits, Has.Count.EqualTo(1));

            _host.System.Damage(PlayerId.Local, "S:0", 5f, GameIds.PlasmaRifle);
            Send();
            Assert.That(_guest.System.Active[0].Hp, Is.EqualTo(_host.Animal(0).Hp));
            Assert.That(_hits, Has.Count.EqualTo(2), "one on the host, one on the guest");
        }

        [Test]
        public void Sync_SendsOnlyWhatIsNearSomeoneOfTheCrew()
        {
            _host.AddPlayer(5f, 35f);
            _host.StartTrip(CreatureTestWorld.Belt(
                CreatureTestWorld.Site("DL-G05", 20f, 20f, 1),
                CreatureTestWorld.Site("DL-G05", 300f, 300f, 524, "F")));
            Assert.That(_host.System.Active, Has.Count.EqualTo(525));

            var size = Send();
            Console.WriteLine($"one near: {size} bytes");
            Assert.That(_guest.System.Active, Has.Count.EqualTo(1));

            _host.Flyers.List.Add(new FakeFlyer(1, new UnityEngine.Vector2(300f, 300f)));
            size = Send();
            Console.WriteLine($"all near: {size} bytes");
            Assert.That(_guest.System.Active, Has.Count.EqualTo(525));
        }

        [Test]
        public void CrewShot_TheHostLooksUpTheDamageAndChecksReach()
        {
            // Weapon numbers live only in the project's own tables.
            _host.Dispose();
            _host = new CreatureTestWorld(useProjectTables: true);
            _host.AddPlayer(5f, 35f);
            var guest = new FakeFlyer(1, new UnityEngine.Vector2(23f, 20f));
            _host.Flyers.List.Add(guest);
            _host.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G05", 20f, 20f, 1)));
            var animal = _host.Animal(0);
            var tool = GameIds.PlasmaRifle;

            guest.Teleport(new UnityEngine.Vector2(200f, 200f));
            _host.System.CrewDamage(s_guest, animal.Id, tool, 1);
            Assert.That(animal.Hp, Is.EqualTo(animal.MaxHp));

            guest.Teleport(new UnityEngine.Vector2(23f, 20f));
            _host.System.CrewDamage(s_guest, animal.Id, tool, 1);
            Assert.That(animal.Hp, Is.LessThan(animal.MaxHp));
        }

        [Test]
        public void ReadSync_BossFallIsPresentationOnlyAndLateJoinDoesNotReplayIt()
        {
            var position = new Vector2(4f, 6f);
            ReadBossFall(null);
            ReadBossFall(position);

            Assert.That(_guest.System.BossFall, Is.EqualTo(position));
            Assert.That(_guest.System.Boss, Is.Null);
            Assert.That(_guest.System.Active, Is.Empty);
            Assert.That(_hits, Is.Empty);

            _guest.StartTrip(CreatureTestWorld.Cinder());
            ReadBossFall(position);
            ReadBossFall(position);
            Assert.That(_guest.System.BossFall, Is.Null);
            Assert.That(_guest.System.BossDeathPosition, Is.EqualTo(position));
        }

        private void ReadBossFall(Vector2? position)
        {
            using var bytes = new MemoryStream();
            using var writer = new BinaryWriter(bytes, Encoding.UTF8, true);
            writer.Write(0); // Creatures.
            writer.Write(false); // Live boss.
            writer.Write(position.HasValue);
            if (position is Vector2 fall)
            {
                writer.Write(fall.x);
                writer.Write(fall.y);
            }
            writer.Write(0); // Hits.

            bytes.Position = 0;
            using var reader = new BinaryReader(bytes);
            _guest.System.ReadSync(reader);
        }

        [Test]
        public void DamageRequest_FromGuest_UsesTheGuestsOwnWeaponLevel()
        {
            Assert.That(DamageFromGuest(level: 2), Is.GreaterThan(DamageFromGuest(level: 1)));
        }

        [Test]
        public void DamageRequest_GuestBreaksBossAnchors_HostAppliesEachShotAndGuestSeesPhase()
        {
            _host.Dispose();
            _host = new CreatureTestWorld(useProjectTables: true);
            EventBus<CreatureHitEvent>.Subscribe(Remember);
            _host.AddPlayer(42f, 6f);
            _host.AddPlayer(48f, 6f);
            var scene = CreatureTestWorld.Cinder();
            _host.StartTrip(scene);
            _guest.StartTrip(scene);
            _host.Step();
            var boss = (BossFight)_host.System.Boss;
            var channel = new RequestChannel(() => PlayerId.Local);
            using var requests = new CreatureRequests(channel, _host.System, new FakeEquipment());
            var north = boss.Anchors[0];
            var before = north.Hp;
            var shot = new DamageCreatureRequest { CreatureId = north.Id, ToolId = GameIds.PlasmaTether, Amount = 999f };

            channel.Deliver(s_guest, shot);

            Assert.That(north.Hp, Is.EqualTo(before - 3f));
            Assert.That(_hits, Has.Count.EqualTo(1));
            foreach (var anchor in boss.Anchors)
            {
                shot.CreatureId = anchor.Id;
                for (var i = 0; i < 20 && anchor.Hp > 0f; i++)
                {
                    channel.Deliver(s_guest, shot);
                }
                Send();
                Assert.That(anchor.Hp, Is.Zero);
                Assert.That(_guest.System.Boss.AnchorsLeft, Is.EqualTo(boss.AnchorsLeft));
                Assert.That(_guest.System.Boss.Phase, Is.EqualTo(boss.Phase));
                Assert.That(_guest.System.TryGet(anchor.Id, out _), Is.False);
            }
            Assert.That(boss.AnchorsLeft, Is.Zero);
            Assert.That(boss.Phase, Is.EqualTo(2));
        }

        private static float DamageFromGuest(int level)
        {
            using var world = new CreatureTestWorld(useProjectTables: true);
            world.AddPlayer(5f, 35f);
            world.Flyers.List.Add(new FakeFlyer(1, new UnityEngine.Vector2(23f, 20f)));
            world.StartTrip(CreatureTestWorld.Belt(CreatureTestWorld.Site("DL-G05", 20f, 20f, 1)));
            var animal = world.Animal(0);
            var equipment = new FakeEquipment();
            equipment.PlayerLevels[s_guest] = level;
            var channel = new RequestChannel(() => PlayerId.Local);
            using var requests = new CreatureRequests(channel, world.System, equipment);

            channel.Deliver(s_guest, new DamageCreatureRequest { CreatureId = animal.Id, ToolId = GameIds.PlasmaRifle });
            return animal.MaxHp - animal.Hp;
        }

        private void Remember(CreatureHitEvent e) => _hits.Add(e);

        private long Send()
        {
            var bytes = new MemoryStream();
            using (var writer = new BinaryWriter(bytes, Encoding.UTF8, true))
            {
                _host.System.WriteSync(writer);
            }

            bytes.Position = 0;
            _guest.System.ReadSync(new BinaryReader(bytes));
            return bytes.Length;
        }

        private sealed class GuestSession : INetSession
        {
            public bool IsHost => false;
            public PlayerId LocalPlayer => s_guest;
            public IReadOnlyList<PlayerId> Players => new[] { PlayerId.Local, s_guest };
            public int WorldSeed => 1;
            public event Action<PlayerId> PlayerJoined { add { } remove { } }
            public event Action<PlayerId> PlayerLeft { add { } remove { } }
        }
    }
}
