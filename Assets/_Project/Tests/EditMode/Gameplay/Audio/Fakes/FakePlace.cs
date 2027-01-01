using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Station;
using Novent.Gameplay.Shared.Storage;
using UnityEngine;

namespace Novent.Tests.Gameplay.Audio
{
    /// <summary>Where the crew is: scene, trip, map and repaired rooms.</summary>
    internal sealed class FakePlace : ISceneFlow, IExpedition, ITripMap, IStation
    {
        public ISet<string> Seen { get; } = new HashSet<string>();

        public HashSet<string> WorkingRooms { get; } = new();

        public GameScene? Scene { get; set; } = GameScene.Station;

        public TripContext Trip { get; set; }

        public MapScene Map { get; set; }

        GameScene? ISceneFlow.Current => Scene;

        TripContext IExpedition.Current => Trip;

        public bool IsHome(PlayerId player) => false;

        MapScene ITripMap.Current => Map;

        public float Elapsed => 0f;

        public TripResult LastResult => null;

        public void GoTo(GameScene scene)
        {
            Scene = scene;
        }

        public Verdict CheckDepart()
        {
            return Verdict.Ok;
        }

        public void AddParticipant(ITripParticipant participant)
        {
        }

        public void RemoveParticipant(ITripParticipant participant)
        {
        }

        public bool TryGetScene(string sceneId, out MapScene scene)
        {
            scene = Map;
            return scene != null;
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
            return Vector2.zero;
        }

        public bool IsWorking(string roomId)
        {
            return WorkingRooms.Contains(roomId);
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
