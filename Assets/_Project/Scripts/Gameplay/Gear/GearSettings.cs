using System;
using UnityEngine;

namespace Novent.Gameplay.Gear
{
    /// <summary>Feel numbers of tools, pickups and drops. Balance numbers are in the design tables.</summary>
    [Serializable]
    public sealed class GearSettings
    {
        [Tooltip("Radius of a resource node for mining tools and the pointer, u.")]
        [SerializeField, Min(0f)] private float _nodeRadius = 0.6f;

        [Tooltip("How far outside a creature's body the pointer still counts as over it, u.")]
        [SerializeField, Min(0f)] private float _hoverPadding = 0.3f;

        [Tooltip("Seconds before a reason is shown again while the trigger stays held.")]
        [SerializeField, Min(0f)] private float _noticeSeconds = 2f;

        [Tooltip("Reach for loose items, containers and drops, u.")]
        [SerializeField, Min(0f)] private float _pickRange = 1.5f;

        [Tooltip("Seconds to hold the bottle key.")]
        [SerializeField, Min(0f)] private float _bottleHoldSeconds = 1.5f;

        [Tooltip("Collision radius of a drifting drop, u.")]
        [SerializeField, Min(0.01f)] private float _dropRadius = 0.22f;

        [Tooltip("Turn between the directions of two drops in a row, radians. Fixed, so a replay is identical.")]
        [SerializeField] private float _dropTurn = 2.4f;

        [Tooltip("Extra reach the host allows a pickup, because the sender moved while the request travelled, u.")]
        [SerializeField, Min(0f)] private float _hostReachLeeway = 1f;

        public float NodeRadius => _nodeRadius;
        public float HoverPadding => _hoverPadding;
        public float NoticeSeconds => _noticeSeconds;
        public float PickRange => _pickRange;
        public float BottleHoldSeconds => _bottleHoldSeconds;
        public float DropRadius => _dropRadius;
        public float DropTurn => _dropTurn;
        public float HostReachLeeway => _hostReachLeeway;
    }
}
