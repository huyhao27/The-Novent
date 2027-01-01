using System;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Events;

namespace Novent.Gameplay.Shared.Station
{
    public static class StationDenial
    {
        public static event Action<PlayerId, TextRef> RemoteDenied;

        public static bool IsAllowed(PlayerId sender, Verdict verdict)
        {
            if (verdict.IsOk)
            {
                return true;
            }
            if (!Services.TryGet<INetSession>(out var session) || session.LocalPlayer == sender)
            {
                Show(verdict.Reason);
            }
            else
            {
                RemoteDenied?.Invoke(sender, verdict.Reason);
            }
            return false;
        }

        public static void Show(TextRef reason)
        {
            EventBus<NoticePostedEvent>.Publish(new NoticePostedEvent(reason, NoticeKind.Warning));
        }
    }
}
