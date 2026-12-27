using System.Collections.Generic;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Looks;
using Novent.Gameplay.Shared.Stage;
using Novent.Gameplay.Shared.Trade;
using UnityEngine;

namespace Novent.Gameplay.TradeViews
{
    /// <summary>Lights the port and lays the shadows of machines and people on its floor.</summary>
    public sealed class PortLight
    {
        private const float CoolingRadius = 0.45f;

        private readonly PlaceLighting _lighting;
        private readonly SceneLightDef _place;
        private readonly TradingLight _trading;
        private readonly PortPainting _painting;
        private readonly PortViewsSettings _settings;
        private readonly List<ShadowCaster> _machines = new();

        /// <param name="painting">Null = the machines of the layout stand in a gray room.</param>
        public PortLight(IPortLayout layout, IContentDatabase content, PortViewsSettings settings, VfxPlayer vfx, PortPainting painting)
        {
            _settings = settings;
            _painting = painting;
            _lighting = new PlaceLighting(settings.Light, new SceneLightTable(content), vfx)
            {
                RoomGain = painting != null ? 1f : settings.Light.RoomGain
            };
            _trading = painting != null ? TradingLight.Read(content) : null;
            _place = _trading?.Place ?? PortPlace.Read(content, layout.Floor);
            if (_place != null)
            {
                _lighting.SetFloor(_place.Id, FloorOutline.Of(layout.Floor));
            }
            if (painting != null)
            {
                _machines.AddRange(painting.Casters);
                return;
            }

            var heights = settings.MachineHeights;
            AddBox(layout.Fabricator, new Vector2(1.2f, 1.2f), heights.x);
            for (var i = 0; i < layout.CounterSlots; i++)
            {
                AddBox(layout.Counter(i), new Vector2(0.8f, 0.8f), settings.CounterHeight);
            }
            AddBox(layout.Stash, new Vector2(1f, 0.8f), settings.CounterHeight);
            _machines.Add(ShadowCaster.Round(layout.Cooling, CoolingRadius, heights.y));
            AddBox(layout.Waste, new Vector2(0.9f, 0.9f), heights.z);
        }

        /// <summary>For this frame only. The gray room has no floor under its ships for a shadow to fall on.</summary>
        public void AddShip(Vector2 position)
        {
            if (_painting != null)
            {
                _lighting.AddCaster(ShadowCaster.Round(position, _settings.ShipShadow.x, _settings.ShipShadow.y));
            }
        }

        public void Refresh(ITradeSession session)
        {
            _trading?.Refresh(session.Docks);
        }

        public void Draw(PortCanvas canvas, in ViewWindow window, float time, float deltaTime, Vector2 walker, bool isWalkerHere)
        {
            _lighting.Aim(_place, 1f);
            foreach (var machine in _machines)
            {
                _lighting.AddCaster(machine);
            }
            if (isWalkerHere)
            {
                _lighting.AddCaster(ShadowCaster.Person(walker));
            }
            _lighting.Draw(window, time, deltaTime, false, canvas.Comfort, canvas.Floor, canvas.LightSheet, canvas.Glow);

            if (isWalkerHere && canvas.Comfort.HasLights &&
                _lighting.TryFindMainLight(walker, out var toLamp, out var color, out var strength))
            {
                RimLight.Set(toLamp, color, strength);
            }
            else
            {
                RimLight.Clear();
            }
        }

        private void AddBox(Vector2 center, Vector2 size, float height)
        {
            var half = size * 0.5f;
            _machines.Add(ShadowCaster.Standing(new[]
            {
                center - half, center + new Vector2(half.x, -half.y), center + half, center + new Vector2(-half.x, half.y)
            }, height));
        }
    }
}
