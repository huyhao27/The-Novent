using System.Collections.Generic;
using Novent.Gameplay.Shared.Stage;
using UnityEngine;

namespace Novent.Gameplay.StationViews
{
    /// <summary>Puts people over the light sheet, so they keep their own colours in a dark room.</summary>
    public static class ActorLayer
    {
        private static readonly List<Renderer> s_renderers = new();

        public static void Lift(Transform root)
        {
            root.GetComponentsInChildren(true, s_renderers);
            foreach (var renderer in s_renderers)
            {
                renderer.sortingOrder = DrawOrder.Actors;
            }
        }
    }
}
