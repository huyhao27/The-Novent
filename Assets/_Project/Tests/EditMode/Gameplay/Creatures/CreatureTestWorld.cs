using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Creatures;
using Novent.Gameplay.Content;
using Novent.Tests.Gameplay.Content;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Creatures;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

namespace Novent.Tests.Gameplay.Creatures
{
    /// <summary>A trip with only creatures in it: real rules, geometry and requests, scripted players.</summary>
    internal sealed class CreatureTestWorld : IDisposable
    {
        public const float StepSeconds = 0.02f;

        private readonly CreatureRequests _requests;

        /// <param name="isExact">Animals start on their site and do not wander, as in the recorded runs.</param>
        public CreatureTestWorld(bool isExact = false, bool useProjectTables = false, Predicate<PlayerId> isHome = null)
        {
            var settings = new CreaturesSettings();
            if (isExact)
            {
                typeof(CreaturesSettings).GetProperty(nameof(CreaturesSettings.ScatterRadius)).SetValue(settings, 0f);
                typeof(CreaturesSettings).GetProperty(nameof(CreaturesSettings.ScatterPerAnimal)).SetValue(settings, 0f);
            }
            System = new CreatureSystem(
                useProjectTables ? new ContentDatabase(ProjectContent.Read("Tables", "*.csv")) : new CreatureTables(isExact),
                Flyers, Story, () => Session, settings, BehaviorRegistry.CreateDefault(), isHome);
            Channel = new RequestChannel(() => Player);
            _requests = new CreatureRequests(Channel, System);
        }

        public CreatureSystem System { get; }

        public RequestChannel Channel { get; }

        public FakeFlyers Flyers { get; } = new();

        public FakeStory Story { get; } = new();

        public INetSession Session { get; set; } = new OfflineSession(1);

        /// <summary>Who sends the next request.</summary>
        public PlayerId Player { get; set; } = PlayerId.Local;

        /// <summary>Steps since the start.</summary>
        public int Tick { get; private set; }

        public float Time => Tick * StepSeconds;

        public FakeFlyer AddPlayer(float x, float z)
        {
            var flyer = new FakeFlyer((ulong)Flyers.List.Count, new Vector2(x, z));
            Flyers.List.Add(flyer);
            return flyer;
        }

        public void StartTrip(MapScene scene, uint seed = 1, int tripIndex = 1)
        {
            System.BeginTrip(new TripContext(tripIndex, seed, DayPhase.Morning));
            System.EnterScene(scene);
        }

        public Creature Animal(int index)
        {
            return (Creature)System.Active[index];
        }

        public void Place(int index, float x, float z, float facingDegrees)
        {
            var body = Animal(index).Body;
            body.Position = new Vector2(x, z);
            body.FacingDegrees = facingDegrees;
        }

        public void Step()
        {
            Tick++;
            foreach (var flyer in Flyers.List)
            {
                flyer.Time = Time;
            }
            System.Step(StepSeconds);
        }

        public void Run(float seconds)
        {
            for (var i = Mathf.RoundToInt(seconds / StepSeconds); i > 0; i--)
            {
                Step();
            }
        }

        public void Hit(string id, float amount, string tool = GameIds.PlasmaTether)
        {
            Channel.Send(new DamageCreatureRequest { CreatureId = id, Amount = amount, ToolId = tool });
        }

        public void Hold(string id, bool isHeld)
        {
            Channel.Send(new HoldCreatureRequest { CreatureId = id, IsHeld = isHeld });
        }

        public static MapScene Belt(params CreatureSite[] sites)
        {
            return Belt(Array.Empty<MapSolid>(), sites);
        }

        public static MapScene Belt(IReadOnlyList<MapSolid> solids, params CreatureSite[] sites)
        {
            return new MapScene
            {
                Id = SceneIds.Belt,
                Geometry = new MapGeometry(solids, new Rect(0f, 0f, 60f, 40f)),
                Creatures = sites
            };
        }

        public static CreatureSite Site(string speciesId, float x, float z, int count, string id = "S")
        {
            return new CreatureSite(id, speciesId, new Vector2(x, z), count);
        }

        public static MapScene Cinder()
        {
            var core = MapSolid.Circle("CORE", "CinderCore", new Vector2(48f, 6f), 1f, 1f);
            var door = MapSolid.Box("D2", "CinderDoor", new Vector2(40f, 6f), new Vector2(0.4f, 6f), 0f, 1f);
            door.IsBlocking = false;
            var solids = new[]
            {
                core, door, Wall(40f, 1.5f, 0.4f, 3f), Wall(40f, 10.5f, 0.4f, 3f),
                Wall(48f, 0f, 16f, 0.4f), Wall(48f, 12f, 16f, 0.4f), Wall(56f, 6f, 0.4f, 12f)
            };
            return new MapScene
            {
                Id = SceneIds.Cinder,
                Geometry = new MapGeometry(solids, new Rect(0f, 0f, 64f, 24f)),
                Doors = new[] { door },
                Zones = new[]
                {
                    new MapZone("C2", "", new[] { new Vector2(8f, 0f), new Vector2(40f, 0f), new Vector2(40f, 12f), new Vector2(8f, 12f) }),
                    new MapZone("C6", "", new[] { new Vector2(40f, 0f), new Vector2(56f, 0f), new Vector2(56f, 12f), new Vector2(40f, 12f) })
                },
                Marks = new[]
                {
                    Mark("CORE", "EnergyCore", 48f, 6f),
                    Mark("NEO-N", "BossAnchor", 48f, 12f),
                    Mark("NEO-S", "BossAnchor", 48f, 0f),
                    Mark("NEO-E", "BossAnchor", 56f, 6f)
                }
            };
        }

        public void Dispose()
        {
            _requests.Dispose();
            EventBusRegistry.ClearAll();
        }

        private static MapSolid Wall(float x, float z, float width, float depth) =>
            MapSolid.Box("wall", "CinderWall", new Vector2(x, z), new Vector2(width, depth), 0f, 1f);

        private static MapMark Mark(string id, string kind, float x, float z)
        {
            return new MapMark(id, kind, new Vector2(x, z), Vector2.one, 0f, 1f);
        }
    }
}
