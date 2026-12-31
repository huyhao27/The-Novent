using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Scene changes around a trip. The views themselves live in the Expedition scene (TripStage).</summary>
    [Serializable]
    public sealed class TripViewsModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(ISceneFlow), typeof(INetSession) };

        private TripFlow _flow;
        private TripCutScreen _screen;
        private int _waysOut;
        private int _waysHome;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            // The session is replaced when a room opens, so it is looked up each time.
            _flow = new TripFlow(Services.Get<ISceneFlow>(), Services.Get<INetSession>, Cut);
            _waysOut = _waysHome = 0;
        }

        public void Uninstall()
        {
            _flow?.Dispose();
            _flow = null;
        }

        private void Cut(bool isOut, Action swap)
        {
            if (_screen != null)
            {
                _screen.Finish();
            }
            // shortcut: counted per run of the game, not per world as the web does; reset on world change if it matters.
            var times = isOut ? ++_waysOut : ++_waysHome;
            _screen = TripCutScreen.Play(TripCut.Of(isOut, times, ViewComfort.Current.IsMotionReduced), swap);
        }
    }
}
