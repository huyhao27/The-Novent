using System.Collections.Generic;
using Novent.Gameplay.Shared.Looks;
using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>The fingers on the floor of Scrapmaw's room, until it tears itself loose.</summary>
    public sealed class FingerShadowView : TripView
    {
        private const string BossRoom = "C6";
        private static readonly Color s_color = new Color32(8, 8, 30, 43);

        private readonly List<Vector2> _corners = new();
        private readonly SceneLightDef _room;

        public FingerShadowView(TripViewKit kit)
            : base(kit)
        {
            kit.Lights.TryGet(BossRoom, out _room);
        }

        public override void Refresh(in TripFrame frame)
        {
            var boss = Kit.Game.Creatures.Boss;
            var weight = Kit.Lighting.Places.WeightOf(_room);
            if (boss == null || boss.Phase > 1 || weight <= 0f || !Kit.Comfort.HasLights)
            {
                return;
            }

            var color = s_color;
            color.a *= weight;
            var sway = Kit.Comfort.IsFlickerReduced || Kit.Comfort.IsMotionReduced ? 0f : FingerShadows.SwayAt(frame.Time);
            for (var layer = FingerShadows.Layers; layer > 0; layer--)
            {
                for (var finger = 0; finger < FingerShadows.Count; finger++)
                {
                    FingerShadows.Shape(_corners, boss.RoomCorePosition, finger, layer, sway);
                    Kit.Haze.AddGroundShape(_corners, color);
                }
            }
        }
    }
}
