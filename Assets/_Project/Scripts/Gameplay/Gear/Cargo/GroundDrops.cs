using System.IO;
using Novent.Gameplay.Shared.Expedition;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Storage;
using UnityEngine;

namespace Novent.Gameplay.Gear.Cargo
{
    /// <summary>
    /// Everything lying loose on the map. A new drop flies off slowly and comes to rest; it stays until
    /// the trip ends.
    /// </summary>
    public sealed class GroundDrops
    {
        private struct Drift
        {
            public Vector2 Direction;
            public float SecondsLeft;
        }

        private const string RuleTable = "FloatRule";
        private const string SpeedRule = "DropSpeed";
        private const string TimeRule = "DropDriftTime";

        private readonly GearSettings _settings;
        private readonly float _speed;
        private readonly float _driftSeconds;
        private readonly List<GroundDrop> _drops = new();

        // Same index as _drops.
        private readonly List<Drift> _drifts = new();
        private int _sequence;

        public GroundDrops(IContentDatabase content, GearSettings settings)
        {
            _settings = settings;
            _speed = ReadRule(content, SpeedRule);
            _driftSeconds = ReadRule(content, TimeRule);
        }

        public IReadOnlyList<GroundDrop> All => _drops;

        public void Add(string sceneId, Vector2 position, ItemAmount item)
        {
            Create(sceneId, position).Item = item;
        }

        public void Add(string sceneId, Vector2 position, in Specimen specimen)
        {
            Create(sceneId, position).Specimen = specimen;
        }

        /// <summary>Puts a node's loot on the map; one saved from an earlier trip lies still.</summary>
        public void Add(string sceneId, NodeLeftover leftover, bool isDrifting)
        {
            var drop = Create(sceneId, leftover.Position);
            drop.Item = leftover.Item;
            drop.Leftover = leftover;
            if (!isDrifting)
            {
                _drifts[_drifts.Count - 1] = default;
            }
        }

        public void Write(BinaryWriter writer)
        {
            writer.Write(_drops.Count);
            foreach (var drop in _drops)
            {
                writer.Write(drop.Id);
                writer.Write(drop.SceneId);
                writer.Write(drop.Position);
                writer.Write(drop.Specimen.HasValue);
                if (drop.Specimen.HasValue)
                {
                    CargoHold.Write(writer, drop.Specimen.Value);
                }
                else
                {
                    writer.Write(drop.Item.ItemId);
                    writer.Write(drop.Item.Quantity);
                }
            }
        }

        /// <summary>Client: the drops the host has. They do not drift by themselves here.</summary>
        public void Read(BinaryReader reader)
        {
            var known = new Dictionary<string, GroundDrop>();
            foreach (var drop in _drops)
            {
                known[drop.Id] = drop;
            }

            _drops.Clear();
            _drifts.Clear();
            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                var id = reader.ReadString();
                var sceneId = reader.ReadString();
                var position = reader.ReadVector2();
                if (!known.TryGetValue(id, out var drop))
                {
                    drop = new GroundDrop(id, sceneId, position);
                }

                drop.Position = position;
                if (reader.ReadBoolean())
                {
                    drop.Specimen = CargoHold.ReadSpecimen(reader);
                }
                else
                {
                    drop.Item = new ItemAmount(reader.ReadString(), reader.ReadInt32());
                }

                _drops.Add(drop);
                _drifts.Add(default);
            }
        }

        public bool TryGet(string id, out GroundDrop drop)
        {
            for (var i = 0; i < _drops.Count; i++)
            {
                if (_drops[i].Id == id)
                {
                    drop = _drops[i];
                    return true;
                }
            }
            drop = null;
            return false;
        }

        public void Remove(GroundDrop drop)
        {
            var index = _drops.IndexOf(drop);
            if (index >= 0)
            {
                if (drop.Leftover != null)
                {
                    drop.Leftover.Item = default;
                }
                _drops.RemoveAt(index);
                _drifts.RemoveAt(index);
            }
        }

        public void Step(MapScene scene, float deltaTime)
        {
            for (var i = 0; i < _drops.Count; i++)
            {
                var drop = _drops[i];
                drop.PreviousPosition = drop.Position;
                var drift = _drifts[i];
                if (drift.SecondsLeft <= 0f || drop.SceneId != scene.Id)
                {
                    continue;
                }
                var distance = _speed * (drift.SecondsLeft / _driftSeconds) * deltaTime;
                drop.Position = scene.Geometry.Slide(drop.Position, drift.Direction * distance, _settings.DropRadius);
                if (drop.Leftover != null)
                {
                    drop.Leftover.Position = drop.Position;
                }
                drift.SecondsLeft = Mathf.Max(0f, drift.SecondsLeft - deltaTime);
                _drifts[i] = drift;
            }
        }

        private GroundDrop Create(string sceneId, Vector2 position)
        {
            _sequence++;
            var angle = _sequence * _settings.DropTurn;
            var drop = new GroundDrop("drop:" + _sequence, sceneId, position);
            _drops.Add(drop);
            _drifts.Add(new Drift
            {
                Direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)),
                SecondsLeft = _driftSeconds
            });
            return drop;
        }

        private static float ReadRule(IContentDatabase content, string id)
        {
            var rows = content.Rows(RuleTable);
            for (var i = 0; i < rows.Count; i++)
            {
                if (rows[i].Id == id)
                {
                    return rows[i].Float("Value");
                }
            }
            throw new KeyNotFoundException($"{RuleTable} has no row '{id}'.");
        }
    }
}
