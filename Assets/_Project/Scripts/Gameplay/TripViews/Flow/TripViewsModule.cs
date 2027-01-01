using System;
using System.Collections.Generic;
using Novent.Core;
using Novent.Core.Modules;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Map;
using Novent.Gameplay.Shared.Player;
using UnityEngine;
using Novent.Gameplay.Shared.Flow;
using Novent.Gameplay.Shared.Visuals;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Scene changes around a trip. The views themselves live in the Expedition scene (TripStage).</summary>
    [Serializable]
    public sealed class TripViewsModule : IGameModule
    {
        private const float WellRadius = 1.75f;

        private static readonly Type[] s_required = { typeof(ISceneFlow), typeof(INetSession) };

        private TripFlow _flow;
        private TripCutScreen _screen;
        private int _waysOut;
        private int _waysHome;
        // The web counts per world; a new session is a new world being opened.
        private INetSession _world;

        public IReadOnlyList<Type> RequiredServices => s_required;

        public void Install()
        {
            // The session is replaced when a room opens, so it is looked up each time.
            _flow = new TripFlow(Services.Get<ISceneFlow>(), Services.Get<INetSession>, Cut);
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
            var world = Services.Get<INetSession>();
            if (world != _world)
            {
                _world = world;
                _waysOut = _waysHome = 0;
            }
            var times = isOut ? ++_waysOut : ++_waysHome;
            var isAtDoor = true;
            if (Services.TryGet<IFlyers>(out var flyers) && flyers.Local is { } flyer
                && Services.TryGet<ITripMap>(out var map) && map.Current?.ReturnArea != null)
            {
                var door = DoorNumbers.Load(Services.Get<IContentFiles>()).Position;
                if (isOut)
                {
                    // The trip begins in the well of the door, as on the web.
                    flyer.Teleport(door);
                }
                else
                {
                    isAtDoor = Vector2.Distance(flyer.Position, door) <= WellRadius;
                }
            }
            _screen = TripCutScreen.Play(TripCut.Of(isOut, times, ViewComfort.Current.IsMotionReduced, isAtDoor), swap);
        }
    }
}
