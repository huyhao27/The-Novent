using System;
using System.IO;
using Novent.Gameplay.Shared.Expedition;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using Novent.Gameplay.Shared.Story;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>
    /// The cryo pods lying in Cinder and the rope. Who tows a pod and whether it was delivered is
    /// shared: it changes only in the request handlers, on the host. Where a towed pod is follows from
    /// its tower's position, so every machine works it out. A pod that is not home when the trip ends
    /// is back in its place on the next one.
    /// </summary>
    public sealed class RescuePods : IRescuePods, IDisposable
    {
        /// <summary>MapMark.Kind of a pod that can be towed.</summary>
        public const string PodMarkKind = "TowPod";
        /// <summary>The tow dock is around the beacon by Cinder's entrance.</summary>
        public const string DockBeaconId = "B1";

        private static readonly Dictionary<string, string> s_milestoneByPod = new()
        {
            { GameIds.PodIngrid, GameIds.MilestoneIngrid },
            { GameIds.PodLinh, GameIds.MilestoneLinh }
        };

        private readonly IFlyers _flyers;
        private readonly IRequestChannel _requests;
        private readonly Func<INetSession> _session;
        private readonly PlayerNumbers _numbers;
        private readonly List<RescuePod> _pods = new();

        private Vector2? _dock;
        private bool _isCrewTrip;

        public RescuePods(IFlyers flyers, IRequestChannel requests, Func<INetSession> session, PlayerNumbers numbers)
        {
            _flyers = flyers ?? throw new ArgumentNullException(nameof(flyers));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _numbers = numbers ?? throw new ArgumentNullException(nameof(numbers));
            _requests.Register<AttachPodRequest>(HandleAttach);
            _requests.Register<ReleasePodRequest>(HandleRelease);
            _requests.Register<DeliverPodRequest>(HandleDeliver);
        }

        public IReadOnlyList<IRescuePod> All => _pods;

        public void Dispose()
        {
            _requests.Unregister<AttachPodRequest>(HandleAttach);
            _requests.Unregister<ReleasePodRequest>(HandleRelease);
            _requests.Unregister<DeliverPodRequest>(HandleDeliver);
        }

        public void BeginTrip(ITripMap map, IStory story, bool isCrewTrip = false)
        {
            EndTrip();
            _isCrewTrip = isCrewTrip;
            if (!map.TryGetScene(SceneIds.Cinder, out var scene))
            {
                return;
            }
            foreach (var mark in scene.Marks)
            {
                if (mark.Kind == PodMarkKind && !IsHome(mark.Id, story))
                {
                    _pods.Add(new RescuePod(mark.Id, scene.Id, mark.Position));
                }
            }
            foreach (var beacon in scene.Beacons)
            {
                if (beacon.Id == DockBeaconId)
                {
                    _dock = beacon.Position;
                }
            }
        }

        /// <summary>Changing space lets go of every rope; the pod waits where it was. Runs on every machine.</summary>
        public void EnterScene()
        {
            for (var i = 0; i < _pods.Count; i++)
            {
                _pods[i].Towers.Clear();
            }
        }

        public void EndTrip()
        {
            _pods.Clear();
            _dock = null;
        }

        /// <summary>The pod a player has on the rope, or null.</summary>
        public RescuePod TowedBy(PlayerId player)
        {
            for (var i = 0; i < _pods.Count; i++)
            {
                if (_pods[i].Towers.Contains(player))
                {
                    return _pods[i];
                }
            }
            return null;
        }

        public RescuePod Find(string podId)
        {
            for (var i = 0; i < _pods.Count; i++)
            {
                if (_pods[i].Id == podId)
                {
                    return _pods[i];
                }
            }
            return null;
        }

        internal bool CanAttach(IRescuePod pod) => pod is RescuePod rescue
            && rescue.Towers.Count < (_isCrewTrip ? 2 : 1);

        /// <summary>Asks the host to let go of whatever the player tows; nothing when they tow nothing.</summary>
        public void RequestRelease(PlayerId player)
        {
            var pod = TowedBy(player);
            if (pod != null)
            {
                _requests.Send(new ReleasePodRequest { PodId = pod.Id, Position = pod.Position });
            }
        }

        /// <summary>Runs after the flyers moved.</summary>
        public void Step()
        {
            // Backwards: on the host a delivery removes the pod while this runs.
            for (var i = _pods.Count - 1; i >= 0; i--)
            {
                var pod = _pods[i];
                pod.BeginStep();
                if (!_isCrewTrip)
                {
                    StepSoloPod(pod);
                    continue;
                }
                var pull = Vector2.zero;
                var pulling = 0;
                for (var j = pod.Towers.Count - 1; j >= 0; j--)
                {
                    if (!_flyers.TryGet(pod.Towers[j], out var tower) || !tower.IsOutside
                        || tower.IsSuffocating || (tower.UsesHostOxygen && tower.Oxygen <= 0f))
                    {
                        if (_session().IsHost)
                        {
                            pod.Towers.RemoveAt(j);
                        }
                        continue;
                    }

                    var offset = tower.Position - pod.Position;
                    var movement = offset - Vector2.ClampMagnitude(offset, _numbers.RopeLength);
                    if (movement.sqrMagnitude > 0f)
                    {
                        pulling++;
                        pull += movement;
                    }
                }
                if (pulling > 0)
                {
                    pod.PlaceAt(pod.Position + pull / pulling);
                }
            }
        }

        private void StepSoloPod(RescuePod pod)
        {
            if (!pod.IsTowed)
            {
                return;
            }
            if (!_flyers.TryGet(pod.Towers[0], out var tower) || !tower.IsOutside || tower.IsSuffocating)
            {
                if (_session().IsHost)
                {
                    pod.Towers.Clear();
                }
                return;
            }
            pod.PlaceAt(tower.Position + Vector2.ClampMagnitude(pod.Position - tower.Position, _numbers.RopeLength));
            if (ReferenceEquals(tower, _flyers.Local) && !pod.IsDeliveryAsked && IsAtDock(pod.Position))
            {
                pod.IsDeliveryAsked = true;
                _requests.Send(new DeliverPodRequest { PodId = pod.Id, Position = pod.Position });
            }
        }

        private static bool IsHome(string podId, IStory story)
        {
            return s_milestoneByPod.TryGetValue(podId, out var milestone) && story.HasReached(milestone);
        }

        private bool IsAtDock(Vector2 position)
        {
            return _dock.HasValue && Vector2.Distance(position, _dock.Value) <= _numbers.DockRadius;
        }

        private void HandleAttach(PlayerId sender, AttachPodRequest request)
        {
            var pod = Find(request.PodId);
            if (!CanAttach(pod) || TowedBy(sender) != null || !_flyers.TryGet(sender, out var flyer)
                || (flyer.UsesHostOxygen && (!flyer.IsOutside || flyer.IsSuffocating || flyer.Oxygen <= 0f)))
            {
                return;
            }
            var reach = _numbers.TowAttachRange + (_isCrewTrip ? 0f : _numbers.RopeLength);
            var position = _isCrewTrip ? flyer.RequestPosition : flyer.Position;
            if (Vector2.Distance(position, pod.Position) > reach)
            {
                return;
            }
            pod.IsDeliveryAsked = false;
            pod.Towers.Add(sender);
        }

        private void HandleRelease(PlayerId sender, ReleasePodRequest request)
        {
            var pod = Find(request.PodId);
            if (pod == null || !pod.Towers.Remove(sender))
            {
                return;
            }
            if (!_isCrewTrip)
            {
                pod.PlaceAt(request.Position);
            }
        }

        private void HandleDeliver(PlayerId sender, DeliverPodRequest request)
        {
            var pod = Find(request.PodId);
            if (_isCrewTrip || pod == null || !pod.Towers.Contains(sender) || !IsAtDock(request.Position))
            {
                return;
            }
            if (_flyers.TryGet(sender, out var flyer) && flyer.UsesHostOxygen
                && (!flyer.IsOutside || flyer.IsSuffocating || flyer.Oxygen <= 0f))
            {
                return;
            }
            _pods.Remove(pod);
            EventBus<PodDeliveredEvent>.Publish(new PodDeliveredEvent(pod.Id));
        }

        public void DeliverDocked()
        {
            if (!_isCrewTrip || !_session().IsHost)
            {
                return;
            }
            for (var i = _pods.Count - 1; i >= 0; i--)
            {
                var pod = _pods[i];
                if (IsAtDock(pod.Position))
                {
                    _pods.RemoveAt(i);
                    EventBus<PodDeliveredEvent>.Publish(new PodDeliveredEvent(pod.Id, isCrewDelivery: true));
                }
            }
        }

        internal void WriteSync(BinaryWriter writer)
        {
            writer.Write(_pods.Count);
            foreach (var pod in _pods)
            {
                writer.Write(pod.Id);
                writer.Write(pod.SceneId);
                writer.Write(pod.Position);
                writer.Write(pod.Towers.Count);
                foreach (var tower in pod.Towers)
                {
                    writer.Write(tower.Value);
                }
            }
        }

        internal void ReadSync(BinaryReader reader)
        {
            _pods.Clear();
            for (var count = reader.ReadInt32(); count > 0; count--)
            {
                var pod = new RescuePod(reader.ReadString(), reader.ReadString(), reader.ReadVector2());
                for (var towers = reader.ReadInt32(); towers > 0; towers--)
                {
                    pod.Towers.Add(new PlayerId(reader.ReadUInt64()));
                }
                _pods.Add(pod);
            }
        }
    }
}
