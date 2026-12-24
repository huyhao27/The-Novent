using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Gameplay.Shared.StationViews;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Registers IWorldMarkers and StationArrival, the parts that outlive the station scene.</summary>
    [Serializable]
    public sealed class StationViewsModule : IGameModule
    {
        [Tooltip("Font of the world labels; needs Vietnamese letters. Empty = Unity's built-in font.")]
        [SerializeField] private Font _font;

        private static readonly Type[] s_required = Array.Empty<Type>();

        [NonSerialized] private StationArrival _arrival;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            _arrival = new StationArrival();
            Services.Register<IWorldMarkers>(new WorldMarkers(_font));
            Services.Register(_arrival);
        }

        public void Uninstall()
        {
            Services.Unregister<IWorldMarkers>();
            Services.Unregister<StationArrival>();
            _arrival?.Dispose();
            _arrival = null;
        }
    }
}
