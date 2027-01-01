using System.Collections.Generic;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    public sealed class RescuePod : IRescuePod
    {
        public RescuePod(string id, string sceneId, Vector2 position)
        {
            Id = id;
            SceneId = sceneId;
            Position = position;
            PreviousPosition = position;
        }

        public string Id { get; }

        public string SceneId { get; }

        public Vector2 Position { get; private set; }

        public Vector2 PreviousPosition { get; private set; }

        public bool IsTowed => Towers.Count > 0;

        public List<PlayerId> Towers { get; } = new();

        /// <summary>The host was asked to take it in; stops asking again while the answer travels.</summary>
        public bool IsDeliveryAsked { get; set; }

        public void BeginStep()
        {
            PreviousPosition = Position;
        }

        public void PlaceAt(Vector2 position)
        {
            Position = position;
        }
    }
}
