using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Map;
using Novent.Gameplay.Map.Scenes;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Story;
using NUnit.Framework;
using UnityEngine;

namespace Novent.Tests.Gameplay.Map
{
    public sealed class TripMapTests
    {
        private const float Step = 0.02f;
        private static readonly PlayerId s_stranger = new(99);

        private FakeProgress _progress;
        private FakeCrew _crew;
        private StillFlyer _flyer;
        private RequestChannel _requests;
        private TripMap _map;
        private MapRequests _handlers;
        private MapInteractions _interactions;
        private List<string> _events;

        [SetUp]
        public void SetUp()
        {
            EventBusRegistry.ClearAll();
            _events = new List<string>();
            EventBus<NodeTakenEvent>.Subscribe(e => _events.Add($"taken {e.Node.Id} by {e.Player.Value}"));
            EventBus<CacheUsedEvent>.Subscribe(e => _events.Add($"cache {e.CacheId} {e.Amount}"));
            EventBus<DoorOpenedEvent>.Subscribe(e => _events.Add($"door {e.DoorId}"));
            EventBus<BeaconFoundEvent>.Subscribe(e => _events.Add($"beacon {e.BeaconId}"));
            EventBus<TripSceneChangedEvent>.Subscribe(e => _events.Add($"scene {e.FromSceneId}>{e.ToSceneId}"));

            _progress = new FakeProgress();
            _crew = new FakeCrew();
            _flyer = new StillFlyer(PlayerId.Local);
            _crew.Add(_flyer);
            _requests = new RequestChannel(() => PlayerId.Local);
            _map = new TripMap(
                MapTestContent.Builder, _progress, _progress, _progress, _progress, () => _crew, Step);
            _handlers = new MapRequests(_map, _requests, () => _crew);
            _interactions = new MapInteractions(_map, _requests);
        }

        [TearDown]
        public void TearDown()
        {
            _handlers.Dispose();
            _map.Dispose();
            EventBusRegistry.ClearAll();
        }

        [Test]
        public void BeginTrip_NewTrip_StartsInBeltWithBothSpacesReady()
        {
            Begin();

            Assert.That(_map.Current.Id, Is.EqualTo(SceneIds.Belt));
            Assert.That(_map.Current.Spawn, Is.EqualTo(new Vector2(0f, 36f)));
            Assert.That(_map.Current.AirlockPoint, Is.EqualTo(_map.Current.Spawn));
            Assert.That(_map.Current.ReturnArea.Value.Contains(new Vector2(-3f, 36f)), Is.True);
            Assert.That(_map.TryGetScene(SceneIds.Cinder, out MapScene cinder), Is.True);
            Assert.That(cinder.ReturnArea, Is.Null);
            Assert.That(_map.TryFindNode("BOX-C3", out _), Is.True);
            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void BeginTrip_MooringBroken_LaysTheFirstTripFindsThatRepairIt()
        {
            Begin();

            var found = new Dictionary<string, int>();
            foreach (var row in MapTestContent.Database.Rows("FirstTripNode"))
            {
                var position = new Vector2(row.Float("PosX"), row.Float("PosZ"));
                var node = _map.Current.Nodes.Single(n => Vector2.Distance(n.Position, position) < 1f);
                Assert.That(node.Definition.Id, Is.EqualTo(row.Text("ResourceNodeID")));
                foreach (var item in node.Loot)
                {
                    found.TryGetValue(item.ItemId, out var held);
                    found[item.ItemId] = held + item.Quantity;
                }
            }
            var mooring = MapTestContent.Database.Rooms.Get(GameIds.RoomMooring);
            foreach (var input in MapTestContent.Database.Recipes.Get(mooring.RepairRecipeId).Inputs)
            {
                Assert.That(found[input.ItemId], Is.GreaterThanOrEqualTo(input.Quantity), input.ItemId);
            }
        }

        [Test]
        public void Scout_FlyingNear_MarksOreOnceTheMooringWorksAndKeepsItForTheDay()
        {
            var fog = new MapFog();
            var scout = new MapScout(_map, _progress, () => _crew, fog, 10f, MapTestContent.Builder.Regions);
            Fly();
            _progress.Rooms.Remove(GameIds.RoomMooring);
            MapNode rock = _map.Current.Nodes.First(candidate => candidate.Definition.Kind != "Loose");
            _flyer.Position = rock.Position + new Vector2(9f, 0f);

            scout.Step(Step);
            Assert.That(fog.Of(_map.Current).IsOpen(rock.Position), Is.True);
            Assert.That(_map.Seen, Has.No.Member(rock.Id));

            _progress.Rooms.Add(GameIds.RoomMooring);
            scout.Step(Step);
            Assert.That(_map.Seen, Has.Member(rock.Id));
            Land(TripOutcome.Returned);
            Fly();

            Assert.That(_map.Seen, Has.Member(rock.Id));
        }

        [Test]
        public void Scout_AtSecondPocketMouth_DiscoversOnePocketForTheDay()
        {
            var scout = new MapScout(_map, _progress, () => _crew, new MapFog(), 10f, MapTestContent.Builder.Regions);
            Fly();
            var pocket = _map.Current.Marks.Single(mark => mark.Id == "NG-4");
            _flyer.Position = new Vector2(240f, 92f) + Vector2.right * pocket.DiscoveryRadius;
            _progress.Rooms.Remove(GameIds.RoomMooring);
            scout.Step(Step);
            Assert.That(_map.Seen, Has.No.Member(pocket.Id));

            _progress.Rooms.Add(GameIds.RoomMooring);
            scout.Step(Step);
            Assert.That(_map.Seen, Has.Member(pocket.Id));
            Assert.That(_map.Current.Marks.Any(mark => mark.Id == "NG-4:2"), Is.False);

            Land(TripOutcome.Returned);
            Fly();
            Assert.That(_map.Seen, Has.Member(pocket.Id));
        }

        [Test]
        public void Scout_InARegion_NamesItAndEveryRegionHasItsLabel()
        {
            var fog = new MapFog();
            var scout = new MapScout(_map, _progress, () => _crew, fog, 10f, MapTestContent.Builder.Regions);
            Begin();
            var labels = _map.Current.Marks.Where(mark => mark.Kind == "AreaLabel").ToList();
            Assert.That(MapTestContent.Builder.Regions.Select(region => region.Id),
                Is.EquivalentTo(labels.Select(mark => mark.Id)));
            MapMark home = labels.First(mark => MapTestContent.Builder.Regions.Any(
                region => region.Id == mark.Id && region.Contains(mark.Position)));
            _flyer.Position = home.Position;

            scout.Step(Step);

            Assert.That(fog.Areas, Is.EqualTo(new[] { home.Id }));
            var again = new MapFog();
            again.Restore(fog.Capture());
            Assert.That(again.Areas, Is.EqualTo(new[] { home.Id }));
        }

        [Test]
        public void Scout_FarAway_MarksNothing()
        {
            _progress.Rooms.Add(GameIds.RoomMooring);
            var scout = new MapScout(_map, _progress, () => _crew, new MapFog(), 10f, MapTestContent.Builder.Regions);
            Begin();
            _flyer.Position = new Vector2(-1000f, -1000f);

            scout.Step(Step);

            Assert.That(_map.Seen, Is.Empty);
        }

        [Test]
        public void EndTrip_RunningTrip_ForgetsEverything()
        {
            Begin();
            _map.EndTrip();

            Assert.That(_map.Current, Is.Null);
            Assert.That(_map.IsRunning, Is.False);
            Assert.That(_map.TryFindNode("BOX-C3", out _), Is.False);
            Assert.That(_map.RimPush(new Vector2(-40f, 36f)), Is.EqualTo(Vector2.zero));
            _requests.Send(new OpenDoorRequest { DoorId = "D1" });
            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void DamageNode_BrokenByAGuest_IsGoneOnTheHost()
        {
            Begin();
            MapNode node = _map.Current.Nodes.First(candidate => candidate.Durability > 0f);

            _requests.Deliver(s_stranger, new DamageNodeRequest { NodeId = node.Id, Amount = node.Durability });

            Assert.That(node.IsDone, Is.True);
            Assert.That(_events, Is.EqualTo(new[] { $"taken {node.Id} by 99" }));
        }

        [Test]
        public void DamageNode_UntilBroken_PublishesOnceAtZero()
        {
            Begin();
            MapNode node = _map.Current.Nodes.First(candidate => candidate.Durability > 0f);
            float half = node.Durability / 2f;

            _requests.Send(new DamageNodeRequest { NodeId = node.Id, Amount = float.NaN });
            _requests.Send(new DamageNodeRequest { NodeId = node.Id, Amount = -5f });
            _requests.Send(new DamageNodeRequest { NodeId = node.Id, Amount = half });
            Assert.That(node.Durability, Is.EqualTo(half));
            Assert.That(_events, Is.Empty);

            _requests.Send(new DamageNodeRequest { NodeId = node.Id, Amount = half + 1f });
            _requests.Send(new DamageNodeRequest { NodeId = node.Id, Amount = half });

            Assert.That(node.IsDone, Is.True);
            Assert.That(_events, Is.EqualTo(new[] { $"taken {node.Id} by 0" }));
        }

        [Test]
        public void TakeNode_FarBrokenOnlyOrOtherSpace_IsRefused()
        {
            Begin();
            MapNode loose = Loose();
            MapNode rock = _map.Current.Nodes.First(candidate => candidate.Durability > 0f);
            _map.TryFindNode("BOX-C2", out MapNode boxInCinder);

            _flyer.Position = loose.Position + new Vector2(5f, 0f);
            _requests.Send(new TakeNodeRequest { NodeId = loose.Id });
            _flyer.Position = rock.Position;
            _requests.Send(new TakeNodeRequest { NodeId = rock.Id });
            _flyer.Position = boxInCinder.Position;
            _requests.Send(new TakeNodeRequest { NodeId = boxInCinder.Id });
            _requests.Send(new TakeNodeRequest { NodeId = null });

            Assert.That(_events, Is.Empty);
        }

        [Test]
        public void TakeNode_TwoPlayersAtOnce_OnlyFirstGetsIt()
        {
            Begin();
            MapNode loose = Loose();
            _flyer.Position = loose.Position;

            _requests.Send(new TakeNodeRequest { NodeId = loose.Id });
            _requests.Send(new TakeNodeRequest { NodeId = loose.Id });

            Assert.That(_events, Is.EqualTo(new[] { $"taken {loose.Id} by 0" }));
        }

        [Test]
        public void UseCache_NearUnusedCache_RestoresOnceEach()
        {
            Begin();
            OxygenCachePoint cache = _map.Current.Caches[0];
            _flyer.Position = cache.Position + new Vector2(20f, 0f);
            _requests.Send(new UseCacheRequest { CacheId = cache.Id });
            Assert.That(cache.IsUsed, Is.False);

            _flyer.Position = cache.Position;
            _requests.Send(new UseCacheRequest { CacheId = cache.Id });
            _requests.Send(new UseCacheRequest { CacheId = cache.Id });

            Assert.That(_events, Is.EqualTo(new[] { $"cache {cache.Id} 60" }));
        }

        [Test]
        public void Collect_AtCache_OffersHoldUntilUsed()
        {
            Begin();
            OxygenCachePoint cache = _map.Current.Caches[0];
            _flyer.Position = cache.Position + new Vector2(1.4f, 0f);

            InteractionOption option = Offered(InteractionKinds.Cache).Single();
            Assert.That(option.HoldSeconds, Is.EqualTo(2f));
            Assert.That(option.Interrupts, Is.EqualTo(InteractionInterrupts.AnyHit));
            Assert.That(_interactions.CanContinue(_flyer, option), Is.True);
            _interactions.Complete(_flyer, option);

            Assert.That(cache.IsUsed, Is.True);
            Assert.That(_interactions.CanContinue(_flyer, option), Is.False);
            Assert.That(Offered(InteractionKinds.Cache), Is.Empty);
        }

        [Test]
        public void EnterPortal_WithoutMooring_ShowsReasonAndStaysClosed()
        {
            Begin();
            _flyer.Position = _map.Current.Portals[0].Area.center;

            InteractionOption option = Offered(InteractionKinds.Portal).Single();
            Assert.That(option.Availability.IsOk, Is.False);
            Assert.That(option.Availability.Reason.Key, Is.EqualTo("map.portal.need-mooring"));
            _interactions.Complete(_flyer, option);

            Assert.That(_map.Current.Id, Is.EqualTo(SceneIds.Belt));
        }

        [Test]
        public void EnterPortal_FarAway_IsRefused()
        {
            Begin();
            _progress.Rooms.Add(GameIds.RoomMooring);
            _flyer.Position = _map.Current.Spawn;

            _requests.Send(new EnterPortalRequest { PortalId = MapBuilder.EnterPortalId });
            _crew = new FakeCrew();
            _requests.Send(new EnterPortalRequest { PortalId = MapBuilder.EnterPortalId });

            Assert.That(_map.Current.Id, Is.EqualTo(SceneIds.Belt));
        }

        [Test]
        public void EnterPortal_ThereAndBack_SwitchesSpaceAndSpawn()
        {
            Begin();
            EnterCinder();
            Assert.That(_map.Current.Id, Is.EqualTo(SceneIds.Cinder));
            Assert.That(_map.Current.Spawn, Is.EqualTo(new Vector2(1.5f, 6f)));

            _flyer.Position = _map.Current.Portals[0].Area.center;
            _interactions.Complete(_flyer, Offered(InteractionKinds.Portal).Single());

            Assert.That(_map.Current.Id, Is.EqualTo(SceneIds.Belt));
            Assert.That(_map.Current.Spawn, Is.EqualTo(new Vector2(100f, 52.9f)));
            Assert.That(_map.Current.SpawnFacingDegrees, Is.EqualTo(270f));
            Assert.That(_events, Is.EqualTo(new[] { "scene belt>cinder", "scene cinder>belt" }));
        }

        [Test]
        public void EnterCinder_DoorPoweredBeforeAndFirstOrderWithLinh_OpensThoseDoorsOnce()
        {
            _progress.Tools.Add(GameIds.PowerKey);
            _progress.Flags.Add(StoryFlags.DoorPowered);
            _progress.Milestones.Add(GameIds.MilestoneFirstOrder);
            _progress.Milestones.Add(GameIds.MilestoneLinh);
            Begin();
            EnterCinder();
            _requests.Send(new OpenDoorRequest { DoorId = "D1" });
            _requests.Send(new OpenDoorRequest { DoorId = "D3" });

            Assert.That(_events, Is.EqualTo(new[] { "door D1", "door D2", "scene belt>cinder" }));
            Assert.That(_map.Current.Doors.Where(door => door.IsBlocking).Select(door => door.Id), Is.EqualTo(new[] { "D3" }));
            Assert.That(ActiveBeacons(), Is.EqualTo(new[] { "B1", "B3" }));
        }

        [Test]
        public void PowerSocket_WithoutKey_IsOfferedWithItsReason()
        {
            Begin();
            EnterCinder();
            _flyer.Position = AtSocket();

            InteractionOption option = Offered(InteractionKinds.PowerSocket).Single();
            _requests.Send(new OpenDoorRequest { DoorId = "D1" });
            Slide(2f);

            Assert.That(option.Availability.IsOk, Is.False);
            Assert.That(_events, Has.No.Member("door D1"));
        }

        [Test]
        public void PowerSocket_KeyOwned_DoorStaysShutUntilPowered()
        {
            _progress.Tools.Add(GameIds.PowerKey);
            Begin();
            EnterCinder();
            Assert.That(_events, Has.No.Member("door D1"));

            _requests.Send(new OpenDoorRequest { DoorId = "D1" });
            Slide(2f);
            Assert.That(_events, Has.No.Member("door D1"), "Powered from across the station.");
        }

        [Test]
        public void EnterCinder_OldWorldWithLinhHome_HasTheDoorOpen()
        {
            _progress.Milestones.Add(GameIds.MilestoneLinh);
            Begin();
            EnterCinder();

            Assert.That(_events, Has.Member("door D1"));
        }

        [Test]
        public void PowerSocket_Powered_SlidesOpenAfterTheDelay()
        {
            _progress.Tools.Add(GameIds.PowerKey);
            Begin();
            EnterCinder();
            _flyer.Position = AtSocket();
            InteractionOption option = Offered(InteractionKinds.PowerSocket).Single();
            Assert.That(option.HoldSeconds, Is.EqualTo(1.5f));

            _interactions.Complete(_flyer, option);
            MapSolid door = _map.Current.Doors.Single(candidate => candidate.Id == "D1");
            Assert.That(Offered(InteractionKinds.PowerSocket), Is.Empty);
            Slide(0.7f);
            Assert.That(door.OpenShare, Is.Zero);
            Slide(0.2f);
            Assert.That(door.OpenShare, Is.InRange(0.1f, 0.4f));
            Assert.That(door.IsBlocking, Is.True);
            Slide(0.4f);

            Assert.That(door.OpenShare, Is.EqualTo(1f));
            Assert.That(_events.Count(line => line == "door D1"), Is.EqualTo(1));
            Assert.That(_map.Current.Geometry.HasLineOfSight(new Vector2(30f, 9f), new Vector2(30f, 15f)), Is.True);
        }

        private Vector2 AtSocket()
        {
            return _map.Current.Sockets.Single().Position + new Vector2(0f, -1f);
        }

        private void Slide(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
            {
                _map.Step(Step);
            }
        }

        [Test]
        public void BossDefeated_FirstTime_OpensWayAndLeavesLootWithCore()
        {
            Begin();
            EnterCinder();
            _events.Clear();
            EventBus<BossDefeatedEvent>.Publish(new BossDefeatedEvent(GameIds.Boss, new Vector2(50f, 5f)));
            EventBus<BossDefeatedEvent>.Publish(new BossDefeatedEvent(GameIds.Boss, new Vector2(50f, 5f)));

            Assert.That(_events, Is.EqualTo(new[] { "door D3" }));
            Assert.That(ActiveBeacons(), Has.Member("B2"));
            MapNode remains = _map.Current.Nodes.Single(node => node.Id == MapBuilder.BossLootNodeId);
            Assert.That(remains.Loot.Single(item => item.ItemId == GameIds.BossCore).Quantity, Is.EqualTo(1));
            Assert.That(_map.Current.Nodes.Count(node => node.Id == "BOX-C6"), Is.EqualTo(1));

            _flyer.Position = remains.Position;
            _requests.Send(new TakeNodeRequest { NodeId = remains.Id });
            Assert.That(remains.IsDone, Is.True);
        }

        [TestCase(48f, 6f)]
        [TestCase(50f, 8f)]
        [TestCase(48f, 11.9f)]
        public void BossDefeated_FallInAnObstructedSpot_LeavesVisibleCollectibleLoot(float x, float z)
        {
            Begin();
            EnterCinder();
            var fall = new Vector2(x, z);
            EventBus<BossDefeatedEvent>.Publish(new BossDefeatedEvent(GameIds.Boss, fall));

            var remains = _map.Current.Nodes.Single(node => node.Id == MapBuilder.BossLootNodeId);
            var pillar = _map.Current.Geometry.Solids.Single(solid => solid.Id == "CINDER:CORE");
            var offset = remains.Position - pillar.Center;
            Assert.That(remains.Position, Is.Not.EqualTo(fall));
            Assert.That(_map.Current.Geometry.IsFree(remains.Position, 0.5f), Is.True);
            Assert.That(offset.x + offset.y <= 0f || Mathf.Abs(offset.x - offset.y) / Mathf.Sqrt(2f) >= pillar.Radius, Is.True);

            _flyer.Position = remains.Position;
            _requests.Send(new TakeNodeRequest { NodeId = remains.Id });
            Assert.That(remains.IsDone, Is.True);
        }

        [Test]
        public void TakeNode_GuestTakesBossLoot_OnlyTheFirstRequestCollectsIt()
        {
            Begin();
            EnterCinder();
            EventBus<BossDefeatedEvent>.Publish(new BossDefeatedEvent(GameIds.Boss, new Vector2(50f, 5f)));
            var remains = _map.Current.Nodes.Single(node => node.Id == MapBuilder.BossLootNodeId);
            var guest = new StillFlyer(new PlayerId(7)) { Position = remains.Position };
            _crew.Add(guest);
            _flyer.Position = remains.Position;
            _events.Clear();
            var take = new TakeNodeRequest { NodeId = remains.Id };

            _requests.Deliver(guest.Owner, take);
            _requests.Deliver(guest.Owner, take);
            _requests.Send(take);

            Assert.That(remains.IsDone, Is.True);
            Assert.That(_events, Is.EqualTo(new[] { $"taken {remains.Id} by {guest.Owner.Value}" }));
        }

        [Test]
        public void BeginTrip_BossDownCoreNotHome_LeavesOnlyCore()
        {
            _progress.Flags.Add(StoryFlags.BossDefeated);
            Begin();

            Assert.That(_map.TryFindNode(MapBuilder.BossLootNodeId, out MapNode remains), Is.True);
            Assert.That(remains.Loot.Select(item => item.ItemId), Is.EqualTo(new[] { GameIds.BossCore }));
            Assert.That(remains.Position, Is.EqualTo(new Vector2(45.5f, 6f)));
            EnterCinder();
            Assert.That(_events, Has.Member("door D3"));
        }

        [TestCase("storage")]
        [TestCase("flag")]
        [TestCase("engine")]
        public void BeginTrip_BossDownCoreHome_LeavesNoRemains(string where)
        {
            _progress.Flags.Add(StoryFlags.BossDefeated);
            switch (where)
            {
                case "storage":
                    _progress.Stored[GameIds.BossCore] = 1;
                    break;
                case "flag":
                    _progress.Flags.Add(StoryFlags.BossLootHome);
                    break;
                default:
                    _progress.Rooms.Add(GameIds.RoomEngine);
                    break;
            }

            Begin();

            Assert.That(_map.TryFindNode(MapBuilder.BossLootNodeId, out _), Is.False);
            Assert.That(_map.TryFindNode("BOX-C6", out _), Is.True);
        }

        [Test]
        public void BeginTrip_BlueprintHome_BoxNoLongerHoldsIt()
        {
            Begin();
            Assert.That(ItemsIn("BOX-C3"), Has.Member("BPR-111"));
            Assert.That(ItemsIn("BOX-C5"), Has.Member("BPR-112"));

            _map.EndTrip();
            _progress.Stored["BPR-111"] = 1;
            Begin();

            Assert.That(ItemsIn("BOX-C3"), Has.No.Member("BPR-111"));
            Assert.That(ItemsIn("BOX-C5"), Has.Member("BPR-112"));
        }

        [Test]
        public void Step_AnyFlyerNearBeacon_FindsItOnce()
        {
            Begin();
            BeaconPoint beacon = _map.Current.Beacons[1];
            _flyer.Position = beacon.Position + new Vector2(30.5f, 0f);
            _map.Step(Step);
            Assert.That(beacon.IsKnown, Is.False);

            _crew.Add(new StillFlyer(s_stranger) { Position = beacon.Position + new Vector2(29.5f, 0f) });
            _map.Step(Step);
            _map.Step(Step);

            Assert.That(beacon.IsKnown, Is.True);
            Assert.That(_events, Is.EqualTo(new[] { $"beacon {beacon.Id}" }));
        }

        [Test]
        public void Step_BeaconBehindClosedDoor_StaysUnknownUntilItLights()
        {
            Begin();
            EnterCinder();
            BeaconPoint beacon = _map.Current.Beacons.Single(candidate => candidate.RequiredDoorId == "D2");
            _flyer.Position = beacon.Position;
            _map.Step(Step);
            Assert.That(beacon.IsKnown, Is.False);

            _progress.Milestones.Add(GameIds.MilestoneFirstOrder);
            _requests.Send(new OpenDoorRequest { DoorId = "D2" });
            _map.Step(Step);
            Assert.That(beacon.IsKnown, Is.False, "The first order alone does not open the door.");

            _progress.Milestones.Add(GameIds.MilestoneLinh);
            _requests.Send(new OpenDoorRequest { DoorId = "D2" });
            _map.Step(Step);

            Assert.That(beacon.IsKnown, Is.True);
        }

        [Test]
        public void RimPush_RecordedFlights_FollowsThem()
        {
            Begin();
            JObject golden = GoldenFiles.Read("rim.json");
            int every = (int)golden["sampleEvery"];
            foreach (JToken flight in golden["cases"])
            {
                _map.EnterScene(_map.Current);
                var position = new Vector2((float)flight["start"][0], (float)flight["start"][1]);
                var wish = new Vector2((float)flight["wish"][0], (float)flight["wish"][1]);
                var track = (JArray)flight["track"];
                for (int i = 0; i < track.Count * every; i++)
                {
                    Vector2 push = _map.RimPush(position);
                    position += (wish * _map.RimInputFactor + push) * Step;
                    if (i % every == every - 1)
                    {
                        JToken expected = track[i / every];
                        string context = $"start {flight["start"]} step {i}";
                        Assert.That(position.x, Is.EqualTo((float)expected[0]).Within(0.02f), context);
                        Assert.That(position.y, Is.EqualTo((float)expected[1]).Within(0.02f), context);
                        Assert.That(_map.RimInputFactor < 1f, Is.EqualTo((int)expected[2] == 1), context);
                    }
                }
            }
        }

        [Test]
        public void RimPush_AfterTeleportOrInCinder_IsZero()
        {
            Begin();
            var outside = new Vector2(-20f, 36f);
            Assert.That(_map.RimPush(outside).magnitude, Is.GreaterThan(0f));
            Assert.That(_map.RimPush(new Vector2(20f, 36f)), Is.EqualTo(Vector2.zero));

            EnterCinder();
            Assert.That(_map.RimPush(outside), Is.EqualTo(Vector2.zero));
            Assert.That(_map.RimInputFactor, Is.EqualTo(1f));
        }

        [Test]
        public void Sync_ClientBuiltFromTheSameSeed_ShowsWhatTheHostTookAndSaw()
        {
            Begin();
            var node = _map.Current.Nodes[0];
            var cache = _map.Current.Caches[0];
            _map.Take(new PlayerId(1), node);
            _map.UseCache(new PlayerId(1), cache);
            var bytes = new System.IO.MemoryStream();
            using (var writer = new System.IO.BinaryWriter(bytes, System.Text.Encoding.UTF8, true))
            {
                _map.WriteSync(writer);
            }

            var client = new TripMap(
                MapTestContent.Builder, _progress, _progress, _progress, _progress, () => _crew, Step);
            client.FollowHost(true);
            client.BeginTrip(new TripContext(1, 267, DayPhase.Morning));
            _events.Clear();
            bytes.Position = 0;
            client.ReadSync(new System.IO.BinaryReader(bytes));

            Assert.That(client.TryFindNode(node.Id, out var there), Is.True);
            Assert.That(there.IsDone, Is.True);
            Assert.That(client.Current.Caches[0].IsUsed, Is.True);
            Assert.That(_events, Is.EqualTo(new[] { $"cache {cache.Id} {cache.Amount}" }));
            client.Dispose();
        }

        [Test]
        public void Chart_BetweenTrips_DrawsTheNextBeltWithoutStartingATrip()
        {
            using var map = new TripMap(MapTestContent.Builder, _progress, _progress, _progress, _progress,
                () => _crew, Step, () => new TripContext(1, 267, DayPhase.Morning));

            MapScene chart = map.Chart;

            Assert.That(chart.Id, Is.EqualTo(SceneIds.Belt));
            Assert.That(map.Chart, Is.SameAs(chart));
            Assert.That(map.Current, Is.Null);
            Assert.That(map.TryFindNode("BOX-C3", out _), Is.False);

            map.BeginTrip(new TripContext(1, 267, DayPhase.Morning));
            Assert.That(map.Chart, Is.SameAs(map.Current));
        }

        private void Begin()
        {
            _map.BeginTrip(new TripContext(1, 267, DayPhase.Morning));
        }

        private void Fly(uint seed = 267, DayPhase phase = DayPhase.Morning)
        {
            _progress.Rooms.Add(GameIds.RoomMooring);
            _map.BeginTrip(new TripContext(1, seed, phase));
        }

        private void Land(TripOutcome outcome)
        {
            _map.EndTrip();
            EventBus<TripEndedEvent>.Publish(new TripEndedEvent(new TripResult { Outcome = outcome }));
        }

        /// <summary>Empties a mined node with one stack left over, a cache and part of a flock.</summary>
        private (string Node, string Cache, string Site) TakeSome()
        {
            MapNode node = _map.Current.Nodes.First(candidate => candidate.Durability > 0f);
            _map.Take(PlayerId.Local, node);
            node.Leftovers.Add(new NodeLeftover(new ItemAmount("RES-101", 2), node.Position));
            node.Leftovers.Add(new NodeLeftover(default, node.Position));
            OxygenCachePoint cache = _map.Current.Caches[0];
            _map.UseCache(PlayerId.Local, cache);
            CreatureSite site = _map.Current.Creatures[0];
            for (int i = 0; i < 2; i++)
            {
                EventBus<CreatureDiedEvent>.Publish(new CreatureDiedEvent($"{site.Id}:{i}", default, site.Position));
            }

            return (node.Id, cache.Id, site.Id);
        }

        private (bool IsDone, int Leftovers, bool IsUsed, int Lost) Look((string Node, string Cache, string Site) taken)
        {
            _map.TryFindNode(taken.Node, out MapNode node);
            return (node.IsDone, node.Leftovers.Count,
                _map.Current.Caches.First(cache => cache.Id == taken.Cache).IsUsed,
                _map.Current.Creatures.First(site => site.Id == taken.Site).Lost);
        }

        [Test]
        public void Day_BroughtHome_StaysTakenOnTheNextTrips()
        {
            Fly();
            var taken = TakeSome();
            _map.Seen.Add("mark");
            Land(TripOutcome.Returned);

            Fly(phase: DayPhase.Afternoon);
            Assert.That(Look(taken), Is.EqualTo((true, 1, true, 2)));
            Assert.That(_map.Seen, Does.Contain("mark"));
            Land(TripOutcome.Returned);

            Fly();
            Assert.That(Look(taken), Is.EqualTo((true, 1, true, 2)));
        }

        [TestCase(TripOutcome.OutOfOxygen)]
        [TestCase(TripOutcome.Abandoned)]
        public void Day_LostTrip_LeavesTheMapAsItWas(TripOutcome outcome)
        {
            Fly();
            var taken = TakeSome();
            _map.Seen.Add("mark");
            Land(outcome);

            Fly();

            Assert.That(Look(taken), Is.EqualTo((false, 0, false, 0)));
            Assert.That(_map.Seen, Is.Empty);
        }

        [Test]
        public void Day_NightFlockIsCountedApartFromTheDayFlock()
        {
            Fly(phase: DayPhase.Evening);
            var taken = TakeSome();
            Land(TripOutcome.Returned);

            Fly(phase: DayPhase.Evening);

            Assert.That(Look(taken), Is.EqualTo((true, 1, true, 2)));
        }

        [Test]
        public void Day_AfterSleeping_IsFresh()
        {
            Fly();
            var taken = TakeSome();
            Land(TripOutcome.Returned);
            EventBus<DayStartedEvent>.Publish(new DayStartedEvent(2));

            // The same seed on purpose: sleeping alone must clear it.
            Fly();

            Assert.That(Look(taken), Is.EqualTo((false, 0, false, 0)));
        }

        [Test]
        public void Day_SavedAndReopened_IsKept()
        {
            Fly();
            var taken = TakeSome();
            Land(TripOutcome.Returned);
            string saved = JsonUtility.ToJson(_map.Capture());
            _map.Restore(JsonUtility.FromJson<MapDaySaveData>(saved));

            Fly();

            Assert.That(Look(taken), Is.EqualTo((true, 1, true, 2)));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void Day_SavedByAnotherMapGenerator_HasNothingTaken(int generator)
        {
            Fly();
            var taken = TakeSome();
            Land(TripOutcome.Returned);
            var saved = JsonUtility.FromJson<MapDaySaveData>(JsonUtility.ToJson(_map.Capture()));
            saved.Generator = generator;
            _map.Restore(saved);

            Fly();

            Assert.That(Look(taken), Is.EqualTo((false, 0, false, 0)));
        }

        [Test]
        public void Day_SaveFromBeforeTheMapWasKept_HasNothingTaken()
        {
            Fly();
            var taken = TakeSome();
            Land(TripOutcome.Returned);
            _map.Restore(null);

            Fly();

            Assert.That(Look(taken), Is.EqualTo((false, 0, false, 0)));
        }

        [Test]
        public void Day_MooringBroken_IsFullyStockedEveryTrip()
        {
            Begin();
            var taken = TakeSome();
            Land(TripOutcome.Returned);

            Begin();

            Assert.That(Look(taken), Is.EqualTo((false, 0, false, 0)));
        }

        private void EnterCinder()
        {
            _progress.Rooms.Add(GameIds.RoomMooring);
            _flyer.Position = _map.Current.Portals[0].Area.center;
            _requests.Send(new EnterPortalRequest { PortalId = MapBuilder.EnterPortalId });
        }

        private MapNode Loose()
        {
            return _map.Current.Nodes.First(node => node.Definition.Kind == "Loose");
        }

        private IEnumerable<string> ItemsIn(string nodeId)
        {
            return _map.TryFindNode(nodeId, out MapNode node) ? node.Loot.Select(item => item.ItemId) : Array.Empty<string>();
        }

        private IEnumerable<string> ActiveBeacons()
        {
            return _map.Current.Beacons.Where(beacon => beacon.IsActive).Select(beacon => beacon.Id).OrderBy(id => id);
        }

        private List<InteractionOption> Offered(string kind)
        {
            var options = new List<InteractionOption>();
            _interactions.Collect(_flyer, options);
            return options.FindAll(option => option.Kind == kind);
        }
    }
}
