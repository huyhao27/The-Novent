using System;
using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Story;
using UnityEngine;

namespace Novent.Tests.Gameplay.Map
{
    /// <summary>A flyer that stays where the test puts it.</summary>
    internal sealed class StillFlyer : IFlyer
    {
        public StillFlyer(PlayerId owner)
        {
            Owner = owner;
        }

        public PlayerId Owner { get; }
        public Vector2 Position { get; set; }
        public Vector2 PreviousPosition => Position;
        public bool CanInteract => true;
        public bool IsDashing => false;
        public Vector2 Velocity => Vector2.zero;
        public float Radius => 0.4f;
        public Vector2 Facing => Vector2.right;
        public FlyerState State => FlyerState.Flying;
        public bool IsInvulnerable => false;
        public float Oxygen => 330f;
        public float MaxOxygen => 330f;
        public float OxygenDrain => 0f;
        public float DashCooldownRemaining => 0f;
        public float DashCooldown => 0f;
        public string TowedPodId => null;
        public float BottleRestoreLeft => 0f;

        public bool TakeHit(in FlyerHit hit)
        {
            return false;
        }

        public float RestoreOxygen(float amount)
        {
            return 0f;
        }

        public void Teleport(Vector2 position)
        {
            Position = position;
        }
    }

    internal sealed class FakeCrew : IFlyers
    {
        private readonly List<IFlyer> _all = new();

        public IFlyer Local => _all.Count > 0 ? _all[0] : null;

        public IReadOnlyList<IFlyer> All => _all;

        public void Add(IFlyer flyer)
        {
            _all.Add(flyer);
        }

        public bool TryGet(PlayerId player, out IFlyer flyer)
        {
            flyer = _all.Find(candidate => candidate.Owner == player);
            return flyer != null;
        }
    }

    /// <summary>What the crew owns and has done, set directly by the test.</summary>
    internal sealed class FakeProgress : IStorage, IEquipment, IStory, IStation
    {
        public Dictionary<string, int> Stored { get; } = new();
        public HashSet<string> Tools { get; } = new();
        public HashSet<string> Milestones { get; } = new();
        public HashSet<string> Flags { get; } = new();
        public HashSet<string> Rooms { get; } = new();

        public int Tally => 0;
        public IReadOnlyDictionary<string, int> Items => Stored;
        public IReadOnlyList<Specimen> Specimens => Array.Empty<Specimen>();
        public IReadOnlyList<string> SelectableTools => Array.Empty<string>();
        public int MaxBottles => 0;
        public string CurrentMilestoneId => null;
        public TextRef Objective => default;
        public string PendingSceneId => null;

        public int Count(string itemId)
        {
            return Stored.TryGetValue(itemId, out int count) ? count : 0;
        }

        public bool Owns(string toolId)
        {
            return Tools.Contains(toolId);
        }

        public bool HasReached(string milestoneId)
        {
            return Milestones.Contains(milestoneId);
        }

        public bool HasFlag(string flag)
        {
            return Flags.Contains(flag);
        }

        public bool IsWorking(string roomId)
        {
            return Rooms.Contains(roomId);
        }

        public int LevelOf(string targetId)
        {
            return 0;
        }

        public IReadOnlyList<string> LoadoutOf(PlayerId player)
        {
            return Array.Empty<string>();
        }

        public int BottlesOf(PlayerId player)
        {
            return 0;
        }

        public FlyerStats StatsOf(PlayerId player)
        {
            return default;
        }

        public Verdict CheckUpgrade(string upgradeId, bool canRefineMissing = false)
        {
            return Verdict.Ok;
        }

        public Verdict CheckRepair(string roomId)
        {
            return Verdict.Ok;
        }

        public MaterialPlan PlanRepair(string roomId)
        {
            return default;
        }
    }
}
