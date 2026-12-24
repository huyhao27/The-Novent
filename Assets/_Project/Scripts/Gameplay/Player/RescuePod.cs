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

        public bool IsTowed => Tower.HasValue;

        /// <summary>Who has it on the rope.</summary>
        public PlayerId? Tower { get; set; }

        /// <summary>The host was asked to take it in; stops asking again while the answer travels.</summary>
        public bool IsDeliveryAsked { get; set; }

        public void BeginStep()
        {
            PreviousPosition = Position;
        }

        /// <summary>A rope that does not stretch: beyond its length the pod is dragged straight in.</summary>
        public void DragBehind(Vector2 tower, float ropeLength)
        {
            Position = tower + Vector2.ClampMagnitude(Position - tower, ropeLength);
        }

        public void PlaceAt(Vector2 position)
        {
            Position = position;
        }
    }
}
