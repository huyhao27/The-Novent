using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Gear;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Interaction;

namespace Novent.Gameplay.Input
{
    /// <summary>
    /// Reads HoldFacts from the running game. Everything is looked up on each call: these services are
    /// registered after the input module, and some only exist during a trip.
    /// </summary>
    public static class HoldFactsReader
    {
        private const int FirstLevel = 1;

        public static HoldFacts Read()
        {
            if (!Services.TryGet<IHoldMode>(out var mode) || !mode.IsTapToHold)
            {
                return default;
            }
            InteractionButton? running = null;
            if (Services.TryGet<IInteractions>(out var interactions) && interactions.Hold is { } hold)
            {
                running = hold.Option.Button;
            }
            var belt = Services.TryGet<IGear>(out var gear) ? gear.Belt : null;
            var isSharing = Services.TryGet<IExpedition>(out var expedition)
                && Services.TryGet<INetSession>(out var session)
                && expedition.TryReadCrewOxygen(session.LocalPlayer, out var oxygen) && oxygen.IsSharing;
            return new HoldFacts(true, running, belt != null && DoesHold(belt.ActiveToolId),
                belt != null && belt.IsBeamActive, isSharing);
        }

        private static bool DoesHold(string toolId)
        {
            if (string.IsNullOrEmpty(toolId))
            {
                return false;
            }
            return toolId == GameIds.PlasmaTether
                || (Services.TryGet<IContentDatabase>(out var content) && content.Mining(toolId, FirstLevel) != null);
        }
    }
}
