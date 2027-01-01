using System.Collections.Generic;
using System.IO;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Expedition;
using UnityEngine;

namespace Novent.Gameplay.Expedition
{
    internal sealed class CrewTripReports
    {
        private readonly Dictionary<string, SavedTripReport> _reports = new();
        private readonly TripCrew _crew;
        private readonly TripLoot _loot;
        private TripResult _mirrored;
        private string _mirrorJson = "";

        public CrewTripReports(TripCrew crew, TripLoot loot)
        {
            _crew = crew;
            _loot = loot;
        }

        public TripResult Local => _crew.IsHost ? Of(_crew.Session.LocalPlayer)?.Result : _mirrored;

        public SavedTripReport Of(PlayerId player) => Of(_crew.ProfileOf(player));

        public SavedTripReport Of(string profile) => _reports.GetValueOrDefault(profile);

        public bool HasPending
        {
            get
            {
                foreach (var report in _reports.Values)
                {
                    if (report.Result.IsAwaitingChoice)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public void Record(PlayerId player, string profile, TripResult result, bool autoKeep = false)
        {
            var cargo = _crew.CargoOf(player);
            if (cargo != null)
            {
                TripLoot.Record(result, cargo, includeBottles: result.Outcome != TripOutcome.Abandoned);
            }
            result.IsCrewReport = true;
            _reports[profile] = new SavedTripReport
            {
                Profile = profile,
                Result = result
            };
            if (result.Outcome == TripOutcome.OutOfOxygen)
            {
                _loot.OfferChoice(result, requireSelection: true);
                if (autoKeep)
                {
                    _loot.KeepBest(result);
                }
            }
            Changed();
        }

        public bool TryKeep(PlayerId player, KeepItemRequest request)
        {
            var result = Of(player)?.Result;
            if (result == null || result.TripIndex != request.TripIndex || !_loot.TryKeep(result, request, store: false))
            {
                return false;
            }
            Changed();
            return true;
        }

        public bool AutoKeep(string profile)
        {
            var result = Of(profile)?.Result;
            if (result == null || !_loot.KeepBest(result))
            {
                return false;
            }
            Changed();
            return true;
        }

        public void AutoKeepAll()
        {
            foreach (var report in _reports.Values)
            {
                _loot.KeepBest(report.Result);
            }
            Changed();
        }

        public void Settle()
        {
            foreach (var report in _reports.Values)
            {
                if (report.IsSettled || report.Result.IsAwaitingChoice)
                {
                    continue;
                }
                report.IsSettled = true;
                if (report.Result.Outcome == TripOutcome.Returned)
                {
                    _loot.StoreAll(report.Result, report.Profile);
                }
                else
                {
                    _loot.StoreKept(report.Result, report.Profile);
                }
            }
        }

        public List<SavedTripReport> Capture() => new(_reports.Values);

        public void Restore(List<SavedTripReport> reports)
        {
            Clear();
            foreach (var report in reports ?? new List<SavedTripReport>())
            {
                if (!string.IsNullOrEmpty(report?.Profile) && report.Result != null)
                {
                    _reports[report.Profile] = report;
                }
            }
        }

        public void Clear()
        {
            _reports.Clear();
            _mirrored = null;
            _mirrorJson = "";
        }

        public void Write(BinaryWriter writer)
        {
            var players = _crew.Players;
            writer.Write(players.Count);
            foreach (var player in players)
            {
                writer.Write(player.Value);
                var result = Of(player)?.Result;
                writer.Write(result == null ? "" : JsonUtility.ToJson(result));
            }
        }

        public void Read(BinaryReader reader)
        {
            var local = "";
            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                var player = new PlayerId(reader.ReadUInt64());
                var json = reader.ReadString();
                if (_crew.IsLocal(player))
                {
                    local = json;
                }
            }
            if (local != _mirrorJson)
            {
                _mirrorJson = local;
                _mirrored = local.Length > 0 ? JsonUtility.FromJson<TripResult>(local) : null;
                Changed();
            }
        }

        private static void Changed() => EventBus<TripReportChangedEvent>.Publish(new TripReportChangedEvent());
    }
}
