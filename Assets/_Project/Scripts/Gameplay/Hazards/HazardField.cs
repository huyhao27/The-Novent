using System.IO;
using System;
using System.Collections.Generic;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Simulation;
using UnityEngine;

namespace Novent.Gameplay.Hazards
{
    /// <summary>
    /// The hazards of the space the crew is in. The clock runs through scene changes, so a hazard is
    /// where it would have been.
    /// </summary>
    public sealed class HazardField : IHazards, ITripParticipant, ISimulationSystem, ITripSynced
    {
        private readonly IReadOnlyDictionary<string, HazardProfile> _profiles;
        private readonly Func<IFlyers> _flyersSource;
        private readonly double _stepSeconds;
        private readonly Func<bool> _cinderPowerLost;
        private bool _isCinder;
        private readonly List<Hazard> _hazards = new();

        private IFlyers _flyers;
        private long _step;

        public HazardField(IReadOnlyDictionary<string, HazardProfile> profiles, float stepSeconds, Func<IFlyers> flyers,
            Func<bool> cinderPowerLost = null)
        {
            _profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            _flyersSource = flyers ?? throw new ArgumentNullException(nameof(flyers));
            _cinderPowerLost = cinderPowerLost;
            // Through decimal: 0.02f widened to double is short enough to end long cycles a step late.
            _stepSeconds = (double)(decimal)stepSeconds;
        }

        public int Order => SimulationOrder.Hazards;

        public bool IsRunning { get; private set; }

        public IReadOnlyList<IHazard> Active => _hazards;

        // Cycles count steps from departure, so the host's count puts both machines on the same beat.
        private const long DriftSteps = 5;

        public string SyncKey => "hazards";

        public void WriteSync(BinaryWriter writer) => writer.Write(_step);

        public void ReadSync(BinaryReader reader)
        {
            var step = reader.ReadInt64();
            if (Math.Abs(step - _step) > DriftSteps)
            {
                _step = step;
            }
        }

        public Vector2 FlowAt(Vector2 point, float radius)
        {
            var flow = Vector2.zero;
            for (var i = 0; i < _hazards.Count; i++)
            {
                var push = _hazards[i].Flow;
                if (push != Vector2.zero && _hazards[i].DistanceTo(point) < radius)
                {
                    flow += push;
                }
            }
            return flow;
        }

        public void BeginTrip(TripContext trip)
        {
            _flyers = _flyersSource();
            _step = 0;
            _hazards.Clear();
            IsRunning = true;
        }

        public void EnterScene(MapScene scene)
        {
            _isCinder = scene.Id == SceneIds.Cinder;
            _hazards.Clear();
            foreach (var site in scene.Hazards)
            {
                if (!_profiles.TryGetValue(site.ProfileId, out var profile))
                {
                    throw new KeyNotFoundException($"Hazard {site.Id} uses the unknown profile '{site.ProfileId}'.");
                }
                var hazard = new Hazard(site, profile);
                hazard.MoveTo(_step, _stepSeconds, IsOff(hazard));
                _hazards.Add(hazard);
            }
        }

        public void EndTrip()
        {
            IsRunning = false;
            _hazards.Clear();
        }

        public void Step(float deltaTime)
        {
            _step++;
            var flyer = _flyers.Local;
            for (var i = 0; i < _hazards.Count; i++)
            {
                var hazard = _hazards[i];
                var isOff = IsOff(hazard);
                hazard.MoveTo(_step, _stepSeconds, isOff);
                if (isOff || flyer == null)
                {
                    continue;
                }
                hazard.TryHit(flyer, _step, _stepSeconds);
                if (flyer.UsesHostOxygen)
                {
                    foreach (var guest in _flyers.All)
                    {
                        if (guest != flyer && guest.UsesHostOxygen)
                        {
                            hazard.TryHit(guest, _step, _stepSeconds);
                        }
                    }
                }
            }
        }

        private bool IsOff(Hazard hazard) =>
            _isCinder && hazard.ProfileId == "H02" && _cinderPowerLost?.Invoke() == true;
    }
}
