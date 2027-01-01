using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Gameplay.Shared.Interaction;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;

namespace Novent.Gameplay.Player
{
    /// <summary>Hold E to hook the rope to a pod, press E to let go.</summary>
    public sealed class PodInteractions : IInteractionProvider
    {
        private readonly RescuePods _pods;
        private readonly Func<ITripMap> _map;
        private readonly IRequestChannel _requests;
        private readonly PlayerNumbers _numbers;

        public PodInteractions(RescuePods pods, Func<ITripMap> map, IRequestChannel requests, PlayerNumbers numbers)
        {
            _pods = pods ?? throw new ArgumentNullException(nameof(pods));
            _map = map ?? throw new ArgumentNullException(nameof(map));
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _numbers = numbers ?? throw new ArgumentNullException(nameof(numbers));
        }

        public void Collect(IInteractionActor actor, List<InteractionOption> options)
        {
            if (!(actor is IFlyer))
            {
                return;
            }
            var towed = _pods.TowedBy(actor.Owner);
            if (towed != null)
            {
                options.Add(new InteractionOption(
                    InteractionKinds.ReleasePod, towed.Id, towed.Position, InteractionPriority.ReleasePod));
                return;
            }

            var pods = _pods.All;
            if (pods.Count == 0)
            {
                return;
            }
            var sceneId = _map().Current?.Id;
            for (var i = 0; i < pods.Count; i++)
            {
                var pod = pods[i];
                if (_pods.CanAttach(pod) && pod.SceneId == sceneId && IsInReach(actor, pod))
                {
                    options.Add(new InteractionOption(
                        InteractionKinds.AttachPod, pod.Id, pod.Position, InteractionPriority.AttachPod, _numbers.TowAttachSeconds));
                }
            }
        }

        public bool CanContinue(IInteractionActor actor, in InteractionOption option)
        {
            var pod = _pods.Find(option.TargetId);
            return pod != null && _pods.CanAttach(pod) && IsInReach(actor, pod);
        }

        public void Complete(IInteractionActor actor, in InteractionOption option)
        {
            if (option.Kind == InteractionKinds.ReleasePod)
            {
                _pods.RequestRelease(actor.Owner);
            }
            else
            {
                _requests.Send(new AttachPodRequest { PodId = option.TargetId });
            }
        }

        private bool IsInReach(IInteractionActor actor, IRescuePod pod)
        {
            return Vector2.Distance(actor.Position, pod.Position) <= _numbers.TowAttachRange;
        }
    }
}
