using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Input;
using Novent.Gameplay.Shared.Simulation;
using Novent.Gameplay.Shared.Trade;

namespace Novent.UI
{
    /// <summary>
    /// Turns "which panels are open" into "who gets the input" and "does the game stand still".
    /// Every service is optional: menus and tests run without a simulation or an input root.
    /// </summary>
    internal sealed class PanelGate
    {
        private IGameInput _input;
        private int _pushed;
        private ISimulation _simulation;
        private bool _isPaused;

        /// <summary>Safe to call every frame: it only acts on a difference.</summary>
        public void Apply(IReadOnlyList<Panel> open)
        {
            var wantsInput = 0;
            var wantsPause = false;
            for (var i = 0; i < open.Count; i++)
            {
                if (open[i] == null)
                {
                    continue;
                }
                wantsInput += open[i].TakesInput ? 1 : 0;
                wantsPause |= open[i].PausesGame;
            }
            ApplyInput(wantsInput);
            // Someone may join while a menu is open; from then on the world has to keep running.
            ApplyPause(wantsPause && IsAlone());
        }

        public void Release()
        {
            ApplyInput(0);
            ApplyPause(false);
        }

        private static bool IsAlone()
        {
            if (Services.TryGet(out ITradePreparation trade) && (trade.ReadyCount > 0 || trade.IsSkipPending))
            {
                return false;
            }
            return (!Services.TryGet(out IExpedition expedition) || (!expedition.IsCrewTrip && !expedition.HasCrewChoiceDeadline))
                && INetSession.IsAlone(Services.TryGet(out INetSession session) ? session : null);
        }

        private void ApplyInput(int wanted)
        {
            Services.TryGet(out IGameInput input);
            if (input != _input)
            {
                // The input root belongs to a scene; a new one starts with nothing pushed.
                _input = input;
                _pushed = 0;
            }
            if (_input == null)
            {
                return;
            }
            for (; _pushed < wanted; _pushed++)
            {
                _input.PushUI();
            }
            for (; _pushed > wanted; _pushed--)
            {
                _input.PopUI();
            }
        }

        private void ApplyPause(bool isPaused)
        {
            Services.TryGet(out ISimulation simulation);
            if (simulation != _simulation)
            {
                _simulation = simulation;
                _isPaused = false;
            }
            if (_simulation != null && _isPaused != isPaused)
            {
                _simulation.SetPaused(this, isPaused);
                _isPaused = isPaused;
            }
        }
    }
}
