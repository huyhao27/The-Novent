using UnityEngine;

namespace Novent.Gameplay.World
{
    /// <summary>
    /// Invisible marker inside a chunk where the generator may place content (GDD II.3.4). Put it on
    /// a child of the MapChunk; the weight biases which slots the generator switches on.
    /// </summary>
    public sealed class ChunkSpawnSlot : MonoBehaviour
    {
        [SerializeField] private SpawnSlotKind _kind = SpawnSlotKind.Resource;

        [Tooltip("Relative chance this slot is used when the generator picks some of the slots of its kind. Above 0.")]
        [Min(0.01f)]
        [SerializeField] private float _weight = 1f;

        public SpawnSlotKind Kind => _kind;

        public float Weight => _weight;
    }
}
