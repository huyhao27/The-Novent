using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Player;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Hazards;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Story;
using UnityEngine;

namespace Novent.Tests.Gameplay.Player
{
    internal sealed class FakeCommands : IPlayerCommands
    {
        public PlayerCommand Current { get; set; }

        public void SetOverride(Func<PlayerCommand> source)
        {
        }
    }

    internal sealed class FakeInteractions : IInteractions
    {
        public readonly List<InteractionInterrupts> Interrupts = new();

        public int CancelCount;

        public IReadOnlyList<InteractionOption> Prompts => Array.Empty<InteractionOption>();

        public InteractionHold? Hold => null;

        public IInteractionActor Actor { get; private set; }

        public void SetActor(IInteractionActor actor)
        {
            Actor = actor;
        }

        public void AddProvider(IInteractionProvider provider)
        {
        }

        public void RemoveProvider(IInteractionProvider provider)
        {
        }

        public void Interrupt(InteractionInterrupts cause)
        {
            Interrupts.Add(cause);
        }

        public void Cancel()
        {
            CancelCount++;
        }
    }

    internal sealed class FakeTripMap : ITripMap
    {
        public ISet<string> Seen { get; } = new HashSet<string>();

        public readonly Dictionary<string, MapScene> Scenes = new();

        public Vector2 Rim;

        public float RimInputFactor { get; set; } = 1f;

        public MapScene Current { get; set; }

        public bool TryGetScene(string sceneId, out MapScene scene)
        {
            return Scenes.TryGetValue(sceneId, out scene);
        }

        public bool TryFindNode(string nodeId, out MapNode node)
        {
            node = null;
            return false;
        }

        public Verdict CheckPortal(string portalId)
        {
            return Verdict.Ok;
        }

        public Vector2 RimPush(Vector2 position)
        {
            return Rim;
        }
    }

    internal sealed class FakeHazards : IHazards
    {
        public readonly List<IHazard> Hazards = new();

        public Func<Vector2, Vector2> Flow = _ => Vector2.zero;

        public IReadOnlyList<IHazard> Active => Hazards;

        public Vector2 FlowAt(Vector2 point, float radius)
        {
            return Flow(point);
        }
    }

    /// <summary>A strip along X at a given height, dangerous to touch.</summary>
    internal sealed class FakeStrip : IHazard
    {
        private readonly float _y;

        public FakeStrip(float y)
        {
            _y = y;
        }

        public string Id => "strip";

        public string ProfileId => "H02";

        public HazardPhase Phase => HazardPhase.Resting;

        public float PhaseProgress => 0f;

        public Vector2 Start => new(-100f, _y);

        public Vector2 End => new(100f, _y);

        public Vector2 Position => Start;

        public Vector2 PreviousPosition => Start;

        public float HalfWidth => 0f;

        public float DistanceTo(Vector2 point)
        {
            return Mathf.Abs(point.y - _y);
        }
    }

    internal sealed class FakeStory : IStory
    {
        public readonly HashSet<string> Reached = new();

        public string CurrentMilestoneId => null;

        public TextRef Objective => default;

        public string PendingSceneId => null;

        public bool HasReached(string milestoneId)
        {
            return Reached.Contains(milestoneId);
        }

        public bool HasFlag(string flag)
        {
            return false;
        }
    }

    internal sealed class FakeEquipment : IEquipment
    {
        public FlyerStats Stats;

        public IReadOnlyList<string> SelectableTools => Array.Empty<string>();

        public int MaxBottles => 0;

        public int LevelOf(string targetId)
        {
            return 0;
        }

        public bool Owns(string toolId)
        {
            return false;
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
            return Stats;
        }

        public Verdict CheckUpgrade(string upgradeId, bool canRefineMissing = false)
        {
            return Verdict.Ok;
        }
    }

    /// <summary>Someone else's flyer, as the network layer would add it.</summary>
    internal sealed class FakeFlyer : IFlyer
    {
        public FakeFlyer(PlayerId owner)
        {
            Owner = owner;
        }

        public PlayerId Owner { get; }

        public Vector2 Position { get; set; }

        public Vector2 PreviousPosition => Position;

        public Vector2 Velocity => Vector2.zero;

        public float Radius => 0.4f;

        public Vector2 Facing => Vector2.right;

        public FlyerState State => FlyerState.Flying;

        public bool CanInteract => true;

        public bool IsDashing => false;

        public bool IsInvulnerable => false;

        public float Oxygen => 330f;

        public float MaxOxygen => 330f;

        public float OxygenDrain => 1f;

        public float DashCooldownRemaining => 0f;

        public float DashCooldown => 1.2f;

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

    /// <summary>A trip with a local flyer in empty space, stepped at 50 Hz.</summary>
    internal sealed class PlayerRig
    {
        public const float Step = 0.02f;

        public static readonly PlayerId Me = PlayerId.Local;

        public readonly FakeCommands Commands = new();
        public readonly FakeInteractions Interactions = new();
        public readonly FakeTripMap Map = new();
        public readonly FakeHazards Hazards = new();
        public readonly FlyerRoster Roster = new();
        public readonly PlayerNumbers Numbers = new();
        public readonly RequestChannel Requests = new(() => PlayerId.Local);
        public readonly RescuePods Pods;
        public readonly FlyerWorld World;

        public FlyerStats Stats = new() { MaxOxygen = 330f, MaxSpeed = 6f, DashCooldown = 1.2f, DamageMultiplier = 1f };

        public PlayerRig()
        {
            Pods = new RescuePods(Roster, Requests, () => new OfflineSession(1), Numbers);
            World = new FlyerWorld(Commands, Interactions, Map, Hazards, Pods);
        }

        public LocalFlyer Flyer { get; private set; }

        public static IMapGeometry Space(params MapSolid[] solids)
        {
            return new MapGeometry(solids, new Rect(-500f, -500f, 1000f, 1000f));
        }

        public LocalFlyer Launch(params MapSolid[] solids) => Launch(false, solids);

        public LocalFlyer Launch(bool isCrewTrip, params MapSolid[] solids)
        {
            Map.Current = new MapScene { Id = SceneIds.Cinder, Geometry = Space(solids) };
            Flyer = new LocalFlyer(Me, Stats, Numbers, new PlayerSettings(), World, isCrewTrip);
            Roster.SetLocal(Flyer);
            Interactions.SetActor(Flyer);
            Flyer.Enter(Map.Current.Geometry, Vector2.zero, 0f);
            return Flyer;
        }

        public void Run(int steps, PlayerCommand command = default)
        {
            for (var i = 0; i < steps; i++)
            {
                Commands.Current = command;
                Flyer.Step(Step);
                Pods.Step();
                command.DashPressed = false;
                command.FirePressed = false;
            }
        }

        /// <summary>Steps until the flyer is at rest; returns how many it took.</summary>
        public int RunToRest(PlayerCommand command = default)
        {
            for (var i = 1; i <= 1000; i++)
            {
                Run(1, command);
                if (Flyer.Velocity == Vector2.zero)
                {
                    return i;
                }
            }
            throw new InvalidOperationException("The flyer never came to rest.");
        }
    }
}
