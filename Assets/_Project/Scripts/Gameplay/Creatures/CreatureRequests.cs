using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Common;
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

        private readonly IEquipment _equipment;

        public CreatureRequests(IRequestChannel requests, CreatureSystem creatures, IEquipment equipment = null)
        {
            _equipment = equipment;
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

        private bool IsFromCrew(PlayerId sender) => _equipment != null && sender != _creatures.LocalPlayer;

        private bool CanUseTools(PlayerId sender) => _creatures.CanUseTools(sender);

        private void HandleDamage(PlayerId sender, DamageCreatureRequest request)
        {
            if (!CanUseTools(sender))
            {
                return;
            }
            if (IsFromCrew(sender))
            {
                _creatures.CrewDamage(sender, request.CreatureId, request.ToolId, _equipment.LevelOf(sender, request.ToolId));
                return;
            }

            _creatures.Damage(sender, request.CreatureId, request.Amount, request.ToolId);
        }

        private void HandleStun(PlayerId sender, StunCreatureRequest request)
        {
            if (!CanUseTools(sender))
            {
                return;
            }
            if (IsFromCrew(sender))
            {
                _creatures.CrewStun(sender, request.CreatureId, _equipment.LevelOf(sender, GameIds.StasisGun));
                return;
            }

            _creatures.Stun(request.CreatureId, request.Seconds);
        }

        private void HandleHold(PlayerId sender, HoldCreatureRequest request)
        {
            if (request.IsHeld)
            {
                if (!CanUseTools(sender))
                {
                    return;
                }
                if (IsFromCrew(sender))
                {
                    _creatures.CrewHold(sender, request.CreatureId);
                }
                else
                {
                    _creatures.Hold(sender, request.CreatureId);
                }
            }
            else
            {
                _creatures.Release(sender, request.CreatureId);
            }
        }

        private void HandleCapture(PlayerId sender, CaptureCreatureRequest request)
        {
            if (CanUseTools(sender))
            {
                _creatures.Capture(sender, request.CreatureId);
            }
        }
    }
}
