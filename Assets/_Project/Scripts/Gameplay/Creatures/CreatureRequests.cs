using System;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Creatures;

namespace Novent.Gameplay.Creatures
{
    /// <summary>Host side of what tools do to creatures.</summary>
    public sealed class CreatureRequests : IDisposable
    {
        private readonly IRequestChannel _requests;
        private readonly CreatureSystem _creatures;

        public CreatureRequests(IRequestChannel requests, CreatureSystem creatures)
        {
            _requests = requests;
            _creatures = creatures;
            _requests.Register<DamageCreatureRequest>(HandleDamage);
            _requests.Register<StunCreatureRequest>(HandleStun);
            _requests.Register<HoldCreatureRequest>(HandleHold);
            _requests.Register<CaptureCreatureRequest>(HandleCapture);
        }

        public void Dispose()
        {
            _requests.Unregister<DamageCreatureRequest>(HandleDamage);
            _requests.Unregister<StunCreatureRequest>(HandleStun);
            _requests.Unregister<HoldCreatureRequest>(HandleHold);
            _requests.Unregister<CaptureCreatureRequest>(HandleCapture);
        }

        private void HandleDamage(PlayerId sender, DamageCreatureRequest request)
        {
            _creatures.Damage(sender, request.CreatureId, request.Amount, request.ToolId);
        }

        private void HandleStun(PlayerId sender, StunCreatureRequest request)
        {
            _creatures.Stun(request.CreatureId, request.Seconds);
        }

        private void HandleHold(PlayerId sender, HoldCreatureRequest request)
        {
            if (request.IsHeld)
            {
                _creatures.Hold(sender, request.CreatureId);
            }
            else
            {
                _creatures.Release(sender, request.CreatureId);
            }
        }

        private void HandleCapture(PlayerId sender, CaptureCreatureRequest request)
        {
            _creatures.Capture(sender, request.CreatureId);
        }
    }
}
