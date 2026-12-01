using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Novent.Gameplay.World
{
    /// <summary>
    /// Root of a hand-built map chunk prefab (guide: Docs/chunk-guide.md). The root sits at the
    /// chunk's south-west corner; the Scene view draws the 40×24 bounds, the four gates (green open,
    /// red closed) and every spawn slot, and turns the outline red while the chunk breaks a rule.
    /// </summary>
    public sealed class MapChunk : MonoBehaviour
    {
        [Tooltip("Stable id the generator and saves use, e.g. outer_open_01. Never rename after it ships.")]
        [SerializeField] private string _chunkId = "";

        [SerializeField] private ChunkKind _kind = ChunkKind.Open;

        [SerializeField] private bool _northOpen = true;
        [SerializeField] private bool _eastOpen = true;
        [SerializeField] private bool _southOpen = true;
        [SerializeField] private bool _westOpen = true;

        [Tooltip("GDD: Reward chunks and anything flagged here only go in the outer half of the belt (columns 3–4).")]
        [SerializeField] private bool _outerHalfOnly;

        public string ChunkId => _chunkId;

        public ChunkKind Kind => _kind;

        public bool OuterHalfOnly => _outerHalfOnly || _kind == ChunkKind.Reward;

        public bool IsOpen(ChunkSide side)
        {
            return side switch
            {
                ChunkSide.North => _northOpen,
                ChunkSide.East => _eastOpen,
                ChunkSide.South => _southOpen,
                _ => _westOpen
            };
        }

        public List<ChunkSide> OpenGates()
        {
            var open = new List<ChunkSide>(4);
            for (var side = ChunkSide.North; side <= ChunkSide.West; side++)
            {
                if (IsOpen(side))
                {
                    open.Add(side);
                }
            }
            return open;
        }

        /// <summary>Spawn slots in chunk-local space.</summary>
        public List<ChunkLayout.Slot> Slots()
        {
            var markers = GetComponentsInChildren<ChunkSpawnSlot>(true);
            var slots = new List<ChunkLayout.Slot>(markers.Length);
            foreach (var marker in markers)
            {
                slots.Add(new ChunkLayout.Slot(marker.Kind, transform.InverseTransformPoint(marker.transform.position), marker.Weight));
            }
            return slots;
        }

        public List<string> Validate()
        {
            var problems = ChunkLayout.Validate(_kind, OpenGates(), Slots());
            if (string.IsNullOrWhiteSpace(_chunkId))
            {
                problems.Add("Chunk id is empty.");
            }
            return problems;
        }

        [ContextMenu("Validate chunk")]
        private void LogValidation()
        {
            var problems = Validate();
            if (problems.Count == 0)
            {
                Debug.Log($"{name}: chunk is valid.", this);
                return;
            }
            Debug.LogWarning($"{name}: {problems.Count} problem(s)\n- {string.Join("\n- ", problems)}", this);
        }

#if UNITY_EDITOR
        [ContextMenu("Add spawn slot")]
        private void AddSpawnSlot()
        {
            var slot = new GameObject("Slot_Resource", typeof(ChunkSpawnSlot));
            Undo.RegisterCreatedObjectUndo(slot, "Add spawn slot");
            slot.transform.SetParent(transform, false);
            slot.transform.localPosition = new Vector3(ChunkLayout.Width / 2f, 0f, ChunkLayout.Depth / 2f);
            Selection.activeGameObject = slot;
        }

        private void OnDrawGizmos()
        {
            var isValid = Validate().Count == 0;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = isValid ? new Color(1f, 1f, 1f, 0.8f) : Color.red;
            var center = new Vector3(ChunkLayout.Width / 2f, 0f, ChunkLayout.Depth / 2f);
            Gizmos.DrawWireCube(center, new Vector3(ChunkLayout.Width, 0f, ChunkLayout.Depth));

            for (var side = ChunkSide.North; side <= ChunkSide.West; side++)
            {
                Gizmos.color = IsOpen(side) ? Color.green : new Color(0.8f, 0.1f, 0.1f);
                var along = side is ChunkSide.North or ChunkSide.South
                    ? new Vector3(ChunkLayout.GateWidth, 0.2f, 0.6f)
                    : new Vector3(0.6f, 0.2f, ChunkLayout.GateWidth);
                Gizmos.DrawCube(ChunkLayout.GateCenter(side), along);
            }

            Gizmos.matrix = Matrix4x4.identity;
            foreach (var marker in GetComponentsInChildren<ChunkSpawnSlot>(true))
            {
                var position = marker.transform.position;
                Gizmos.color = SlotColor(marker.Kind);
                Gizmos.DrawSphere(position, 0.3f + 0.2f * Mathf.Min(marker.Weight, 5f));
                Handles.Label(position + Vector3.up, $"{marker.Kind} ×{marker.Weight:0.##}");
            }
            Handles.Label(transform.position + new Vector3(0f, 1f, ChunkLayout.Depth + 1f), $"{_chunkId} ({_kind})");
        }

        private static Color SlotColor(SpawnSlotKind kind)
        {
            return kind switch
            {
                SpawnSlotKind.Resource => new Color(1f, 0.8f, 0.2f),
                SpawnSlotKind.RareResource => new Color(1f, 0.4f, 1f),
                SpawnSlotKind.Driftlife => new Color(0.3f, 0.8f, 1f),
                SpawnSlotKind.Hazard => new Color(1f, 0.3f, 0.2f),
                SpawnSlotKind.Beacon => Color.white,
                _ => new Color(0.5f, 1f, 0.5f)
            };
        }
#endif
    }
}
