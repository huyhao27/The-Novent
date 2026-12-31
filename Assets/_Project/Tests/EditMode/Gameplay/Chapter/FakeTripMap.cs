using System;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using UnityEngine;

using System.Collections.Generic;

namespace Novent.Tests.Gameplay.Chapter
{
    /// <summary>A map with a corridor at x &lt; 0 and one beacon; the test sets the current scene.</summary>
    public sealed class FakeTripMap : ITripMap
    {
        public ISet<string> Seen { get; } = new HashSet<string>();

        public static readonly Vector2 InCorridor = new(-2f, 0f);
        public static readonly Vector2 Outside = new(20f, 0f);
        public static readonly Vector2 AtBeacon = new(50f, 0f);

        public BeaconPoint Beacon { get; } = new("B1", AtBeacon, null);

        public MapScene Current { get; set; }

        public MapScene NewBelt()
        {
            return new MapScene
            {
                Id = SceneIds.Belt,
                ReturnArea = new Rect(-5f, -10f, 5f, 20f),
                Beacons = new[] { Beacon }
            };
        }

        public bool TryGetScene(string sceneId, out MapScene scene) => throw new NotSupportedException();

        public bool TryFindNode(string nodeId, out MapNode node) => throw new NotSupportedException();

        public Verdict CheckPortal(string portalId) => throw new NotSupportedException();

        public Vector2 RimPush(Vector2 position) => Vector2.zero;
    }
}
