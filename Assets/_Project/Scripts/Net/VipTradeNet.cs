using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Core;
using Novent.Gameplay.Shared.Trade;
using Unity.Collections;
using Unity.Netcode;

namespace Novent.Net
{
    /// <summary>Lives on the host's world-state object, so joining clients receive the current VIP view.</summary>
    public sealed class VipTradeNet : NetworkBehaviour
    {
        private readonly NetworkVariable<VipTradeStateData> _state = new();
        private ISyncedVipTrade _trade;

        public override void OnNetworkSpawn()
        {
            if (!Services.TryGet(out _trade))
            {
                return;
            }
            if (IsServer)
            {
                Write();
            }
            else
            {
                _state.OnValueChanged += HandleChanged;
                Push(_state.Value);
            }
        }

        public override void OnNetworkDespawn()
        {
            _state.OnValueChanged -= HandleChanged;
            if (!IsServer)
            {
                _trade?.ApplyVipState(null);
            }
            _trade = null;
        }

        private void LateUpdate()
        {
            if (IsSpawned && IsServer && _trade != null)
            {
                Write();
            }
        }

        private void Write()
        {
            var view = _trade.CaptureVipState();
            var state = new VipTradeStateData
            {
                Scene = new FixedString64Bytes(view.PendingSceneId ?? string.Empty),
                Guest = new FixedString64Bytes(view.VisitingGuestId ?? string.Empty),
                Line = new FixedString64Bytes(view.VisitLineId ?? string.Empty),
                IsCoreRecipeUnlocked = view.IsCoreRecipeUnlocked,
                IsSignRecipeUnlocked = view.IsSignRecipeUnlocked,
                HasTrumboSign = view.HasTrumboSign,
                ElonkoFlightLaps = view.ElonkoFlightLaps
            };
            if (!state.Equals(_state.Value))
            {
                _state.Value = state;
            }
        }

        private void HandleChanged(VipTradeStateData previous, VipTradeStateData current)
        {
            Push(current);
        }

        private void Push(VipTradeStateData state)
        {
            _trade.ApplyVipState(new VipTradeSnapshot
            {
                PendingSceneId = state.Scene.IsEmpty ? null : state.Scene.ToString(),
                VisitingGuestId = state.Guest.IsEmpty ? null : state.Guest.ToString(),
                VisitLineId = state.Line.IsEmpty ? null : state.Line.ToString(),
                IsCoreRecipeUnlocked = state.IsCoreRecipeUnlocked,
                IsSignRecipeUnlocked = state.IsSignRecipeUnlocked,
                HasTrumboSign = state.HasTrumboSign,
                ElonkoFlightLaps = state.ElonkoFlightLaps
            });
            EventBus<StationStateChangedEvent>.Publish(new StationStateChangedEvent());
        }
    }
}
