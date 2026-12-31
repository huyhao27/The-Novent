using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Storage;
using UnityEngine;

namespace Novent.Gameplay.Shared.Gear
{
    /// <summary>A dropped item or specimen floating on the map. Shared: anyone may pick it up.</summary>
    public sealed class GroundDrop
    {
        private ItemAmount _item;

        public GroundDrop(string id, string sceneId, Vector2 position)
        {
            Id = id;
            SceneId = sceneId;
            Position = position;
            PreviousPosition = position;
        }

        public string Id { get; }

        public string SceneId { get; }

        public Vector2 Position { get; set; }

        /// <summary>Position one step ago, for smooth drawing while it drifts.</summary>
        public Vector2 PreviousPosition { get; set; }

        /// <summary>Empty ItemId when this is a specimen.</summary>
        public ItemAmount Item
        {
            get => _item;
            set
            {
                _item = value;
                if (Leftover != null)
                {
                    Leftover.Item = value;
                }
            }
        }

        /// <summary>Set for loot of a node, so it is still there on the next trip of the day.</summary>
        public NodeLeftover Leftover { get; set; }

        public Specimen? Specimen { get; set; }
    }
}
