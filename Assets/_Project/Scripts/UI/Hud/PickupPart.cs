using System;
using Novent.Core;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Events;
using Novent.UI.Screens;
using Novent.UI.Theme;
using Novent.UI.Widgets;
using UnityEngine;

namespace Novent.UI.Hud
{
    /// <summary>"+3 cable (0,6 kg)" for a few seconds after picking something up.</summary>
    public sealed class PickupPart : HudPart
    {
        private const string SpecimenMark = "/live";

        [SerializeField] private UiToast[] _lines = Array.Empty<UiToast>();

        private IContentDatabase _content;
        private PickupFeed _feed;

        protected override void OnBegin()
        {
            _content = Services.Get<IContentDatabase>();
            _feed ??= new PickupFeed(_lines.Length, Settings.PickupSeconds);
            _feed.Clear();
            Draw();
            EventBus<LootCollectedEvent>.Subscribe(HandleLoot);
        }

        protected override void OnEnd()
        {
            EventBus<LootCollectedEvent>.Unsubscribe(HandleLoot);
        }

        public override void Refresh(float deltaTime)
        {
            if (_feed.Tick(deltaTime))
            {
                Draw();
            }
        }

        private void HandleLoot(LootCollectedEvent e)
        {
            if (e.Player == Services.Get<INetSession>().LocalPlayer)
            {
                _feed.Add(e.IsSpecimen ? e.ItemId + SpecimenMark : e.ItemId, e.Quantity);
                Draw();
            }
        }

        private void Draw()
        {
            for (var i = 0; i < _lines.Length; i++)
            {
                if (i >= _feed.Items.Count)
                {
                    _lines[i].Hide();
                    continue;
                }
                var pickup = _feed.Items[i];
                _lines[i].Show(LineOf(pickup), pickup.Id, null, ColorRole.Text);
            }
        }

        private string LineOf(Pickup pickup)
        {
            if (pickup.Id.EndsWith(SpecimenMark, StringComparison.Ordinal))
            {
                var speciesId = pickup.Id.Substring(0, pickup.Id.Length - SpecimenMark.Length);
                return Text.Get("ui.hud.pickup", pickup.Quantity, Text.Name(speciesId));
            }
            return _content.Items.TryGet(pickup.Id, out var item)
                ? Text.Get("ui.hud.pickup-weight", pickup.Quantity, Text.Name(pickup.Id), Text.Number(item.UnitWeightKg * pickup.Quantity))
                : Text.Get("ui.hud.pickup", pickup.Quantity, Text.Name(pickup.Id));
        }
    }
}
