using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Novent.Gameplay.Hazards
{
    /// <summary>
    /// Reads the HazardProfile and HazardMotion rows of the map file. A null cell takes the value
    /// proposed in TempValues, where design keeps numbers that are not settled yet.
    /// </summary>
    public sealed class HazardProfileReader
    {
        public const string MapFile = "BeltAndCinder";

        private const string ProfileTable = "HazardProfile";
        private const string MotionTable = "HazardMotion";
        private const string IdColumn = "HazardProfileID";
        private const string TimedLoop = "Timed";
        private const string FlowPush = "Flow";

        private readonly JObject _map;

        public HazardProfileReader(string mapJson)
        {
            _map = JObject.Parse(mapJson);
        }

        public Dictionary<string, HazardProfile> Read()
        {
            var profiles = new Dictionary<string, HazardProfile>();
            foreach (var row in Rows(ProfileTable))
            {
                var id = (string)row[IdColumn];
                profiles.Add(id, ReadOne(id, row, MotionOf(id)));
            }
            return profiles;
        }

        private HazardProfile ReadOne(string id, JToken row, JToken motion)
        {
            var isDrifting = (string)motion["LoopMode"] != TimedLoop;
            return new HazardProfile
            {
                Id = id,
                IsDrifting = isDrifting,
                IsFlow = (string)motion["PushMode"] == FlowPush,
                HalfWidth = isDrifting
                    ? Required(ProfileTable, id, row, "Radius")
                    : Required(ProfileTable, id, row, "Width") * 0.5f,
                WarningSeconds = Required(ProfileTable, id, row, "TelegraphDuration"),
                ActiveSeconds = isDrifting ? 0f : Required(ProfileTable, id, row, "ActiveDuration"),
                RestSeconds = Required(ProfileTable, id, row, "Cooldown"),
                MoveSpeed = Required(MotionTable, id, motion, "MoveSpeed"),
                OxygenDamage = Required(ProfileTable, id, row, "OxyDamage"),
                PushSpeed = Required(MotionTable, id, motion, "PushSpeed"),
                PushSeconds = Optional(MotionTable, id, motion, "PushDuration") ?? 0f,
                StunSeconds = Required(MotionTable, id, motion, "StunDuration"),
                HitIntervalSeconds = Optional(ProfileTable, id, row, "HitInterval") ?? 0f,
                MaxHitsPerActivation = (int)(Optional(MotionTable, id, motion, "MaxHitsPerActivation") ?? 0f)
            };
        }

        private JToken MotionOf(string id)
        {
            foreach (var row in Rows(MotionTable))
            {
                if ((string)row[IdColumn] == id)
                {
                    return row;
                }
            }
            throw new KeyNotFoundException($"{MapFile}.json has no {MotionTable} row for {id}.");
        }

        private float Required(string table, string id, JToken row, string field)
        {
            return Optional(table, id, row, field)
                ?? throw new KeyNotFoundException($"{MapFile}.json has no number {table}.{id}.{field}.");
        }

        private float? Optional(string table, string id, JToken row, string field)
        {
            var value = row[field];
            return value == null || value.Type == JTokenType.Null ? Proposed(table, id, field) : (float)value;
        }

        // A proposal for the exact row beats the one for every row ("*").
        private float? Proposed(string table, string id, string field)
        {
            float? forEveryRow = null;
            foreach (var proposal in Rows("TempValues"))
            {
                if ((string)proposal["Table"] != table || (string)proposal["Field"] != field)
                {
                    continue;
                }
                var row = (string)proposal["RowID"];
                if (row == id)
                {
                    return (float)proposal["Value"];
                }
                if (row == "*")
                {
                    forEveryRow = (float)proposal["Value"];
                }
            }
            return forEveryRow;
        }

        private IEnumerable<JToken> Rows(string table)
        {
            return _map[table] as JArray ?? (IEnumerable<JToken>)Array.Empty<JToken>();
        }
    }
}
