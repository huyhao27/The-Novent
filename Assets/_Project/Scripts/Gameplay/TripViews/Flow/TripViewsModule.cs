using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Flow;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Scene changes around a trip. The views themselves live in the Expedition scene (TripStage).</summary>
    [Serializable]
    public sealed class TripViewsModule : IGameModule
    {
        private static readonly Type[] s_required = { typeof(ISceneFlow), typeof(INetSession) };

        private TripFlow _flow;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            // The session is replaced when a room opens, so it is looked up each time.
            _flow = new TripFlow(Services.Get<ISceneFlow>(), Services.Get<INetSession>);
        }

        public void Uninstall()
        {
            _flow?.Dispose();
            _flow = null;
        }
    }
}
