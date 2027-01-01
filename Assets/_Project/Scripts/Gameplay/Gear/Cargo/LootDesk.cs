using Novent.Gameplay.Shared.Expedition;
using System.IO;
using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Gear.Tools;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Storage;
using UnityEngine;

namespace Novent.Gameplay.Gear.Cargo
{
    /// <summary>
    /// Host side of loot: every player's Cargo and the drops on the map. The only place that changes
    /// either, so one item never ends up in two hands. On a client nothing here runs; its Cargo and
    /// drops come from synced state.
    /// </summary>
    public sealed class LootDesk : IDisposable, ITripSynced
    {
        private readonly IContentDatabase _content;
        private readonly IRequestChannel _requests;
        private readonly IEquipment _equipment;
        private readonly Func<INetSession> _session;
        private readonly GearSettings _settings;
        private readonly Dictionary<PlayerId, CargoHold> _holds = new();
        private IFlyers _flyers;
        private MapScene _scene;
        private GroundDrops _drops;
        private readonly HashSet<string> _visited = new();

        // How often each player's hold was too full, so that a client can be told on its own screen.
        private readonly Dictionary<PlayerId, int> _fulls = new();
        private bool _hasHostLoot;

        public LootDesk(
            IContentDatabase content,
            IRequestChannel requests,
            IEquipment equipment,
            Func<INetSession> session,
            GearSettings settings)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _equipment = equipment ?? throw new ArgumentNullException(nameof(equipment));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));

            _requests.Register<DropCargoRequest>(HandleDropCargo);
            _requests.Register<PickDropRequest>(HandlePickDrop);
            _requests.Register<UseBottleRequest>(HandleUseBottle);
            EventBus<NodeTakenEvent>.Subscribe(HandleNodeTaken);
            EventBus<CreatureCapturedEvent>.Subscribe(HandleCreatureCaptured);
            EventBus<CreatureDiedEvent>.Subscribe(HandleCreatureDied);
        }

        public IReadOnlyList<GroundDrop> Drops => _drops != null ? _drops.All : Array.Empty<GroundDrop>();

        private bool IsSettling => _scene != null && _session().IsHost;

        public void Dispose()
        {
            _requests.Unregister<DropCargoRequest>(HandleDropCargo);
            _requests.Unregister<PickDropRequest>(HandlePickDrop);
            _requests.Unregister<UseBottleRequest>(HandleUseBottle);
            EventBus<NodeTakenEvent>.Unsubscribe(HandleNodeTaken);
            EventBus<CreatureCapturedEvent>.Unsubscribe(HandleCreatureCaptured);
            EventBus<CreatureDiedEvent>.Unsubscribe(HandleCreatureDied);
        }

        public CargoHold HoldOf(PlayerId player)
        {
            if (_holds.TryGetValue(player, out var hold))
            {
                return hold;
            }

            // Someone who joined after departure gets an empty hold the first time it is asked for.
            if (_drops == null || !IsInSession(player))
            {
                return null;
            }

            hold = new CargoHold(_content, _equipment.StatsOf(player).CargoGrams, _equipment.BottlesOf(player));
            _holds.Add(player, hold);
            return hold;
        }

        public void BeginTrip(IFlyers flyers)
        {
            _flyers = flyers;
            _drops = new GroundDrops(_content, _settings);
            _holds.Clear();
            _visited.Clear();
            _fulls.Clear();
            _hasHostLoot = false;
            var players = _session().Players;
            for (var i = 0; i < players.Count; i++)
            {
                _holds[players[i]] = new CargoHold(
                    _content, _equipment.StatsOf(players[i]).CargoGrams, _equipment.BottlesOf(players[i]));
            }
        }

        public void EnterScene(MapScene scene)
        {
            _scene = scene;
            // Only the first visit: what is dropped during this trip already has its drop.
            if (!IsSettling || !_visited.Add(scene.Id))
            {
                return;
            }
            foreach (var node in scene.Nodes)
            {
                foreach (var leftover in node.Leftovers)
                {
                    _drops.Add(scene.Id, leftover, isDrifting: false);
                }
            }
        }

        public void EndTrip()
        {
            _holds.Clear();
            _drops = null;
            _scene = null;
            _flyers = null;
        }

        public void Step(float deltaTime)
        {
            _drops.Step(_scene, deltaTime);
        }

        public string SyncKey => "loot";

        public void WriteSync(BinaryWriter writer)
        {
            var players = _session().Players;
            writer.Write(players.Count);
            for (var i = 0; i < players.Count; i++)
            {
                writer.Write(players[i].Value);
                HoldOf(players[i]).Write(writer);
                writer.Write(_fulls.TryGetValue(players[i], out var fulls) ? fulls : 0);
            }

            _drops.Write(writer);
        }

        public void ReadSync(BinaryReader reader)
        {
            var local = _session().LocalPlayer;
            var gained = new List<(string Id, int Quantity, bool IsSpecimen)>();
            var isFull = false;
            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                var player = new PlayerId(reader.ReadUInt64());
                var hold = HoldOf(player)
                    ?? new CargoHold(_content, _equipment.StatsOf(player).CargoGrams, 0);
                var before = player == local ? new List<ItemAmount>(hold.Items) : null;
                var held = player == local ? new List<Specimen>(hold.Specimens) : null;
                hold.Read(reader);
                _holds[player] = hold;
                var fulls = reader.ReadInt32();
                if (player != local)
                {
                    continue;
                }

                foreach (var item in hold.Items)
                {
                    var had = before.Find(other => other.ItemId == item.ItemId).Quantity;
                    if (item.Quantity > had)
                    {
                        gained.Add((item.ItemId, item.Quantity - had, false));
                    }
                }

                foreach (var specimen in hold.Specimens)
                {
                    if (!held.Exists(other => other.Id == specimen.Id))
                    {
                        gained.Add((specimen.SpeciesId, 1, true));
                    }
                }

                isFull = fulls > (_fulls.TryGetValue(local, out var seen) ? seen : 0);
                _fulls[local] = fulls;
            }

            _drops.Read(reader);

            // What was already there when this machine arrived is not news.
            if (_hasHostLoot)
            {
                foreach (var (id, quantity, isSpecimen) in gained)
                {
                    PublishCollected(local, id, quantity, isSpecimen);
                }

                if (isFull)
                {
                    NoteCargoFull(local);
                }
            }

            _hasHostLoot = true;
        }

        private bool IsInSession(PlayerId player)
        {
            var players = _session().Players;
            for (var i = 0; i < players.Count; i++)
            {
                if (players[i] == player)
                {
                    return true;
                }
            }

            return false;
        }

        private void HandleNodeTaken(NodeTakenEvent e)
        {
            if (!IsSettling)
            {
                return;
            }
            var isLoose = e.Node.Definition.Kind == NodeKinds.Loose;
            var hold = isLoose ? HoldOf(e.Player) : null;
            for (var i = 0; i < e.Node.Loot.Count; i++)
            {
                var item = e.Node.Loot[i];
                var left = item.Quantity - (hold != null ? Collect(e.Player, hold, item) : 0);
                if (left <= 0)
                {
                    continue;
                }
                var leftover = new NodeLeftover(new ItemAmount(item.ItemId, left), e.Node.Position);
                e.Node.Leftovers.Add(leftover);
                _drops.Add(_scene.Id, leftover, isDrifting: true);
                if (isLoose)
                {
                    NoteCargoFull(e.Player);
                }
            }
        }

        private void HandleCreatureCaptured(CreatureCapturedEvent e)
        {
            if (!IsSettling)
            {
                return;
            }
            var hold = HoldOf(e.Player);
            if (hold != null && Collect(e.Player, hold, e.Specimen))
            {
                return;
            }
            _drops.Add(_scene.Id, e.Position, e.Specimen);
            NoteCargoFull(e.Player);
        }

        private void HandleCreatureDied(CreatureDiedEvent e)
        {
            // The boss leaves its loot on the map, not a carcass.
            if (IsSettling && !string.IsNullOrEmpty(e.Remains.SpeciesId))
            {
                _drops.Add(_scene.Id, e.Position, e.Remains);
            }
        }

        private void HandleDropCargo(PlayerId sender, DropCargoRequest request)
        {
            var hold = HoldOf(sender);
            if (!IsSettling || hold == null || !TryGetActingFlyer(sender, out var flyer))
            {
                return;
            }
            if (!string.IsNullOrEmpty(request.SpecimenId))
            {
                if (hold.TryTake(request.SpecimenId, out var specimen))
                {
                    _drops.Add(_scene.Id, flyer.Position, specimen);
                    EventBus<CargoDroppedEvent>.Publish(new CargoDroppedEvent(flyer.Position));
                }
                return;
            }
            var taken = hold.Take(request.ItemId, request.Quantity);
            if (taken > 0)
            {
                _drops.Add(_scene.Id, flyer.Position, new ItemAmount(request.ItemId, taken));
                EventBus<CargoDroppedEvent>.Publish(new CargoDroppedEvent(flyer.Position));
            }
        }

        private void HandlePickDrop(PlayerId sender, PickDropRequest request)
        {
            var hold = HoldOf(sender);
            if (!IsSettling || hold == null
                || !_drops.TryGet(request.DropId, out var drop)
                || drop.SceneId != _scene.Id
                || !TryGetActingFlyer(sender, out var flyer)
                || Vector2.Distance(flyer.Position, drop.Position) > _settings.PickRange + _settings.HostReachLeeway)
            {
                return;
            }

            if (drop.Specimen.HasValue)
            {
                if (Collect(sender, hold, drop.Specimen.Value))
                {
                    _drops.Remove(drop);
                }
                else
                {
                    NoteCargoFull(sender);
                }
                return;
            }

            var added = Collect(sender, hold, drop.Item);
            if (added == drop.Item.Quantity)
            {
                _drops.Remove(drop);
                return;
            }
            // Takes what fits; the rest stays where it is.
            drop.Item = new ItemAmount(drop.Item.ItemId, drop.Item.Quantity - added);
            if (added == 0)
            {
                NoteCargoFull(sender);
            }
        }

        private void HandleUseBottle(PlayerId sender, UseBottleRequest request)
        {
            if (!IsSettling)
            {
                return;
            }
            var hold = HoldOf(sender);
            if (_flyers.Local?.UsesHostOxygen != true)
            {
                hold?.TryUseBottle();
                return;
            }
            if (hold != null && TryGetActingFlyer(sender, out var flyer)
                && !flyer.IsDashing && flyer.BottleRestoreLeft > 0f && flyer.Oxygen < flyer.MaxOxygen
                && hold.TryUseBottle())
            {
                flyer.RestoreOxygen(_content.Number("OxygenConsumable", GameIds.OxygenBottle, "RestoreAmount"));
            }
        }

        private bool TryGetActingFlyer(PlayerId player, out IFlyer flyer)
        {
            return _flyers.TryGet(player, out flyer) && (!flyer.UsesHostOxygen
                || (flyer.IsOutside && !flyer.IsSuffocating && flyer.Oxygen > 0f));
        }

        private int Collect(PlayerId player, CargoHold hold, in ItemAmount item)
        {
            var added = hold.Add(item.ItemId, item.Quantity);
            if (added > 0)
            {
                PublishCollected(player, item.ItemId, added, false);
            }
            return added;
        }

        private bool Collect(PlayerId player, CargoHold hold, in Specimen specimen)
        {
            if (!hold.TryAdd(specimen))
            {
                return false;
            }
            PublishCollected(player, specimen.SpeciesId, 1, true);
            return true;
        }

        // Both messages belong on the player's own machine, and the event bus does not cross the network.
        private void PublishCollected(PlayerId player, string id, int quantity, bool isSpecimen)
        {
            if (player == _session().LocalPlayer)
            {
                EventBus<LootCollectedEvent>.Publish(new LootCollectedEvent(player, id, quantity, isSpecimen));
            }
        }

        private void NoteCargoFull(PlayerId player)
        {
            if (_session().IsHost)
            {
                _fulls[player] = (_fulls.TryGetValue(player, out var fulls) ? fulls : 0) + 1;
            }

            if (player == _session().LocalPlayer)
            {
                EventBus<NoticePostedEvent>.Publish(
                    new NoticePostedEvent(GearText.CargoFull.Reason, NoticeKind.Warning));
            }
        }
    }
}
