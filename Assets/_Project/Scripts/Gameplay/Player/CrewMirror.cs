using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Core;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Visuals;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// The others as this machine shows them: flyers join the roster while both are outside in the
    /// same space, walkers are listed for the station and port to draw.
    /// </summary>
    public sealed class CrewMirror : ICrewMirror, IRemoteWalkers, ISimulationSystem
    {
        private readonly FlyerRoster _roster;
        private readonly IWalker _walker;
        private readonly float _radius;
        private readonly Func<INetSession> _session;
        private readonly Func<string> _scene;
        private readonly Func<ITripMap> _map;

        private readonly Dictionary<PlayerId, RemoteFlyer> _flyers = new();
        private readonly Dictionary<PlayerId, RemoteWalker> _walkers = new();
        private readonly List<IRemoteWalker> _walking = new();
        private readonly HashSet<PlayerId> _heard = new();
        private readonly List<PlayerId> _gone = new();

        /// <param name="scene">Name of the loaded game scene.</param>
        public CrewMirror(FlyerRoster roster, IWalker walker, float radius, Func<INetSession> session,
            Func<string> scene, Func<ITripMap> map)
        {
            _roster = roster;
            _walker = walker;
            _radius = radius;
            _session = session;
            _scene = scene;
            _map = map;
        }

        public IReadOnlyList<IRemoteWalker> All => _walking;

        public int Order => SimulationOrder.Player;

        public bool IsRunning => _flyers.Count > 0 || _walkers.Count > 0;

        public CrewSample ReadLocal()
        {
            var player = _session().LocalPlayer;
            var sample = new CrewSample { Player = player.Value, Place = "", Tool = "", TowedPod = "" };
            if (Services.TryGet<ICharacterChoice>(out var choice))
            {
                sample.Character = CharacterRoster.IndexOf(choice.LocalCharacterId);
            }

            var flyer = _roster.Local;
            if (flyer != null)
            {
                sample.IsFlying = true;
                sample.Place = _map()?.Current?.Id ?? "";
                sample.Position = flyer.Position;
                sample.Velocity = flyer.Velocity;
                sample.Facing = flyer.Facing;
                sample.Aim = flyer.Facing;
                sample.State = flyer.State;
                sample.CanInteract = flyer.CanInteract;
                sample.IsDashing = flyer.IsDashing;
                sample.IsInvulnerable = flyer.IsInvulnerable;
                sample.Oxygen = flyer.Oxygen;
                sample.MaxOxygen = flyer.MaxOxygen;
                sample.TowedPod = flyer.TowedPodId ?? "";
                if (Services.TryGet<IGear>(out var gear) && gear.Belt is { } belt)
                {
                    sample.Aim = belt.Aim;
                    sample.IsAiming = belt.IsBeamActive || belt.CooldownRatio > 0f;
                    sample.Tool = belt.ActiveToolId ?? "";
                    if (belt.ActiveToolId != null && Services.TryGet<IEquipment>(out var equipment))
                    {
                        sample.ToolLevel = (byte)equipment.LevelOf(belt.ActiveToolId);
                    }
                }
            }
            else if (_walker.IsActive)
            {
                sample.Place = _scene() ?? "";
                sample.Position = _walker.Position;
                sample.Velocity = _walker.Velocity;
                sample.Facing = _walker.Facing;
                sample.StepRate = _walker.StepRate;
            }
            return sample;
        }

        public void Apply(IReadOnlyList<CrewSample> others)
        {
            var me = _session().LocalPlayer;
            var here = _roster.Local != null ? _map()?.Current?.Id : null;
            _heard.Clear();
            for (var i = 0; i < others.Count; i++)
            {
                var sample = others[i];
                var player = new PlayerId(sample.Player);
                if (player == me || string.IsNullOrEmpty(sample.Place))
                {
                    continue;
                }
                _heard.Add(player);
                if (sample.IsFlying)
                {
                    RemoveWalker(player);
                    if (here != sample.Place)
                    {
                        RemoveFlyer(player);
                        continue;
                    }
                    if (!_flyers.TryGetValue(player, out var flyer))
                    {
                        _flyers[player] = flyer = new RemoteFlyer(player, _radius);
                    }
                    flyer.Hear(sample);
                    // The roster is emptied when a trip ends, so look rather than remember.
                    if (!_roster.TryGet(player, out var known) || known != flyer)
                    {
                        _roster.AddRemote(flyer);
                    }
                }
                else
                {
                    RemoveFlyer(player);
                    if (!_walkers.TryGetValue(player, out var walker))
                    {
                        _walkers[player] = walker = new RemoteWalker(player);
                        _walking.Add(walker);
                    }
                    walker.Hear(sample);
                }
            }
            RemoveSilent();
        }

        public void Step(float deltaTime)
        {
            foreach (var flyer in _flyers.Values)
            {
                flyer.Step(deltaTime);
            }
            foreach (var walker in _walkers.Values)
            {
                walker.Step(deltaTime);
            }
        }

        private void RemoveSilent()
        {
            _gone.Clear();
            foreach (var player in _flyers.Keys)
            {
                if (!_heard.Contains(player))
                {
                    _gone.Add(player);
                }
            }
            foreach (var player in _walkers.Keys)
            {
                if (!_heard.Contains(player))
                {
                    _gone.Add(player);
                }
            }
            foreach (var player in _gone)
            {
                RemoveFlyer(player);
                RemoveWalker(player);
            }
        }

        private void RemoveFlyer(PlayerId player)
        {
            if (_flyers.Remove(player))
            {
                _roster.RemoveRemote(player);
            }
        }

        private void RemoveWalker(PlayerId player)
        {
            if (_walkers.TryGetValue(player, out var walker))
            {
                _walkers.Remove(player);
                _walking.Remove(walker);
            }
        }
    }
}
