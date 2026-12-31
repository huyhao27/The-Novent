using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Novent.Gameplay.Shared.Content;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// Reads PlayerNumbers from the one-row profiles in the map file. ThamSoDon.csv wins where both
    /// have the number, because that is the table designers edit. A number found in neither throws.
    /// </summary>
    public sealed class PlayerNumbersReader
    {
        public const string MapFile = "BeltAndCinder";

        private readonly IContentDatabase _content;
        private readonly JObject _map;

        public PlayerNumbersReader(IContentDatabase content, string mapJson)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _map = JObject.Parse(mapJson);
        }

        public PlayerNumbers Read()
        {
            return new PlayerNumbers
            {
                Acceleration = Number("PlayerMovement", "Acceleration"),
                Deceleration = Number("PlayerMovement", "Deceleration"),
                ReleaseDeceleration = Number("PlayerMovement", "BrakeDeceleration"),
                CornerCorrection = Number("PlayerMovement", "CornerCorrection"),
                ExternalSpeedCap = Number("PlayerMovement", "ExternalForceSpeedCap"),
                BodyRadius = Number("PlayerExtra", "BodyRadius"),
                ReverseMultiplier = Number("PlayerExtra", "ReverseAccelerationMultiplier"),
                StuckEjectSeconds = Number("PlayerExtra", "StuckEjectTime"),
                DashSpeed = Number("DashProfile", "DashSpeed"),
                DashSeconds = Number("DashProfile", "DashDuration"),
                DashOxygenCost = Number("DashProfile", "DashOxyCost"),
                DashInvulnerableSeconds = Number("DashProfile", "InvulnerabilityDuration"),
                OxygenPerSecond = Number("OxygenProfile", "BaseConsumption"),
                EnvironmentMultiplier = Number("EnvironmentProfile", "BaseOxyMultiplier"),
                HalfWarningRatio = Number("OxyWarningProfile", "LowThreshold"),
                LowWarningRatio = Number("OxyWarningProfile", "CriticalThreshold"),
                CriticalWarningRatio = Number("OxyWarningProfile", "EmergencyThreshold"),
                BottleRestoreRatio = Number("OxygenConsumable", "TotalRestoreCapRatio"),
                OxygenByDistance = ByDistance(),
                OneMarkMultiplier = _content.Number("OxygenHudRule", "c1", "OneMarkMultiplier"),
                TwoMarkMultiplier = _content.Number("OxygenHudRule", "c1", "TwoMarkMultiplier"),
                TowAttachRange = Number("TowProfile", "AttachRange"),
                TowAttachSeconds = Number("TowProfile", "AttachDuration"),
                RopeLength = Number("TowProfile", "RopeLength"),
                TowSpeedMultiplier = Number("TowProfile", "SoloSpeedMultiplier"),
                TowOxygenMultiplier = Number("TowProfile", "TowOxyMultiplier"),
                DockRadius = Number("TowProfile", "ReceiptRadius"),
                WalkSpeed = OnFoot("WalkSpeed"),
                JogSpeed = OnFoot("MoveSpeed"),
                JogDelaySeconds = OnFoot("JogDelaySeconds"),
                JogBlendSeconds = OnFoot("JogBlendSeconds"),
                PortSpeed = OnFoot("PortMoveSpeed"),
                CarrySpeedRatio = OnFoot("CarrySpeedRatio"),
                WalkAcceleration = OnFoot("Acceleration"),
                WalkDeceleration = OnFoot("Deceleration"),
                WalkTurnSpeed = OnFoot("TurnSpeed"),
                WalkCadence = OnFoot("WalkCadence"),
                StrideCadence = OnFoot("StrideCadence")
            };
        }

        private Vector2[] ByDistance()
        {
            var rows = _content.Rows("OxygenDistance");
            var points = new Vector2[rows.Count];
            for (var i = 0; i < points.Length; i++)
            {
                points[i] = new Vector2(rows[i].Float("Distance"), rows[i].Float("ConsumptionMultiplier"));
            }
            return points;
        }

        private float OnFoot(string field)
        {
            return _content.Number("StationMovement", "c1", field);
        }

        private float Number(string table, string field)
        {
            var row = Row(table);
            // Profiles name their id first; the column is not always "<Table>ID".
            var id = (string)((JProperty)row.First).Value;
            return _content.TryNumber(table, id, field, out var value) ? value : Value(row, table, field);
        }

        private JObject Row(string table)
        {
            return _map[table] is JArray { Count: > 0 } rows
                ? (JObject)rows[0]
                : throw new KeyNotFoundException($"{MapFile}.json has no {table} row.");
        }

        private static float Value(JObject row, string table, string field)
        {
            var value = row[field];
            return value == null || value.Type == JTokenType.Null
                ? throw new KeyNotFoundException($"{MapFile}.json has no number {table}.{field}.")
                : (float)value;
        }
    }
}
