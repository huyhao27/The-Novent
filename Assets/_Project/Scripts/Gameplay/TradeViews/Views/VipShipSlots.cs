using Novent.Core;
using Novent.Core.Events;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    public sealed class VipShipSlots : MonoBehaviour
    {
        [Tooltip("Use dialogue at the station. In the trading scene, use the timed VIP visit.")]
        [SerializeField] private bool _isStation;
        [SerializeField] private GameObject _elonkoShip;
        [SerializeField] private GameObject _trumboShip;
        [SerializeField] private GameObject _trumboSign;

        private IVipTrade _vip;
        private string _speakingGuest;

        private void OnEnable()
        {
            Services.TryGet(out _vip);
            if (_isStation)
            {
                EventBus<DialogueLineShownEvent>.Subscribe(HandleLine);
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (_isStation)
            {
                EventBus<DialogueLineShownEvent>.Unsubscribe(HandleLine);
            }
            _speakingGuest = null;
        }

        private void Update()
        {
            Refresh();
        }

        private void HandleLine(DialogueLineShownEvent e)
        {
            _speakingGuest = e.SceneId switch
            {
                "fizzo-gap" or "fizzo-nhan" => VipOrder.Elonko,
                "dobu-gap" or "dobu-nhan" => VipOrder.Trumbo,
                _ => null
            };
        }

        private void Refresh()
        {
            var guest = _isStation ? _speakingGuest : _vip?.VisitingGuestId;
            Show(_elonkoShip, guest == VipOrder.Elonko);
            Show(_trumboShip, guest == VipOrder.Trumbo);
            Show(_trumboSign, _isStation && _vip?.HasTrumboSign == true);
        }

        private static void Show(GameObject slot, bool isVisible)
        {
            if (slot != null && slot.activeSelf != isVisible)
            {
                slot.SetActive(isVisible);
            }
        }
    }
}
