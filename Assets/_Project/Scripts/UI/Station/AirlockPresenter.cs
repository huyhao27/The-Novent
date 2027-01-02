using System;
using System.Collections.Generic;
using Novent.Core.Requests;
using Novent.Core.Session;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Equipment;
using Novent.Gameplay.Shared.Expedition;
using Novent.Gameplay.Shared.Storage;
using Novent.UI.Screens;
using Novent.UI.Menu;

namespace Novent.UI.Station
{
    /// <summary>Pack for a trip: three free tool slots, bottles, suit numbers, go.</summary>
    public sealed class AirlockPresenter : ScreenPresenter
    {
        private readonly IEquipment _equipment;
        private readonly IStorage _storage;
        private readonly IDayCycle _day;
        private readonly IExpedition _expedition;
        private readonly IRequestChannel _requests;
        private readonly Func<PlayerId> _player;
        private readonly Func<string> _characterId;
        private readonly IStationOxygen _oxygen;
        private readonly Func<bool> _isTapToHold;
        private readonly Func<IReadOnlyList<PlayerId>> _players;
        private bool _hasDepartureIntent;
        private bool _isPumping;
        private readonly ItemPicker _picker = new();

        // 0 = the player has not picked a slot; then the first empty one is used.
        private int _slot;

        public AirlockPresenter(
            UiText text,
            IScreenHost host,
            IEquipment equipment,
            IStorage storage,
            IDayCycle day,
            IExpedition expedition,
            IRequestChannel requests,
            Func<PlayerId> player, Func<string> characterId, IStationOxygen oxygen, Func<bool> isTapToHold,
            Func<IReadOnlyList<PlayerId>> players)
            : base(text, host)
        {
            _equipment = equipment;
            _storage = storage;
            _day = day;
            _expedition = expedition;
            _requests = requests;
            _player = player;
            _characterId = characterId;
            _oxygen = oxygen;
            _isTapToHold = isTapToHold;
            _players = players;
        }

        public bool IsPumping => _isPumping;

        public override void Reset()
        {
            _slot = 0;
            _isPumping = false;
            _hasDepartureIntent = false;
            _picker.Clear();
        }

        public override void Select(string id)
        {
            _picker.Select(id);
        }

        /// <summary>A tool already on the belt comes off; another one goes into the marked slot.</summary>
        public override void Activate(string id)
        {
            var loadout = _equipment.LoadoutOf(_player());
            for (var slot = 1; slot < loadout.Count; slot++)
            {
                if (loadout[slot] == id)
                {
                    _requests.Send(new SetLoadoutRequest { Slot = slot, ToolId = null });
                    return;
                }
            }
            _requests.Send(new SetLoadoutRequest { Slot = TargetSlot(loadout), ToolId = id });
            _slot = 0;
        }

        public override void ActivateSide(string id)
        {
            _slot = int.Parse(id);
        }

        public override void Step(int delta)
        {
            _requests.Send(new SetBottlesRequest { Count = _equipment.BottlesOf(_player()) + delta });
        }

        public override ScreenModel Build()
        {
            var isNight = _day.Phase == DayPhase.Evening;
            var loadout = _equipment.LoadoutOf(_player());
            var model = new ScreenModel
            {
                Title = Text.Get("ui.airlock.title"),
                Subtitle = Text.Get(_day.Phase switch
                {
                    DayPhase.Morning => "ui.airlock.day",
                    DayPhase.Afternoon => "ui.airlock.afternoon",
                    DayPhase.Evening => "ui.airlock.night",
                    _ => "daycycle.time-to-sleep"
                }),
                PictureId = CharacterCards.Standing(_characterId()),
                EmptyText = Text.Get("ui.airlock.no-tools"),
                SideTitle = Text.Get("ui.airlock.belt"),
                LinesTitle = Text.Get("ui.airlock.suit")
            };
            foreach (var toolId in _equipment.SelectableTools)
            {
                var isWorn = IndexOf(loadout, toolId) > 0;
                model.Items.Add(new ItemModel
                {
                    Id = toolId,
                    IconId = toolId,
                    Title = Text.Name(toolId),
                    Value = Text.Get(isWorn ? "ui.airlock.worn" : "ui.airlock.not-worn"),
                    Mark = isWorn ? ItemMark.Enough : ItemMark.None
                });
            }
            _picker.Mark(model.Items);
            AddSlots(model.Side, loadout);
            AddSuit(model.Lines);
            var players = _players();
            for (var i = 0; i < players.Count; i++)
            {
                var player = players[i];
                var status = _oxygen.OxygenOf(player);
                if ((players.Count > 1 && status.IsReadyToDepart) || (player != _player() && status.IsPumping))
                {
                    model.Lines.Add(new ItemModel
                    {
                        Id = player.ToString(),
                        Title = Text.Get(status.IsReadyToDepart ? "ui.airlock.ready" : "ui.airlock.pumping", i + 1)
                    });
                }
            }
            if (_hasDepartureIntent && _player() != PlayerId.Local && !_oxygen.OxygenOf(PlayerId.Local).IsFull)
            {
                model.Note = Text.Get("ui.airlock.wait-host-oxygen");
            }
            model.Stepper = Bottles();

            var verdict = _expedition.CheckDepart();
            var tank = _oxygen.OxygenOf(_player());
            if (tank.IsFull)
            {
                _isPumping = false;
            }
            var tap = _isTapToHold();
            var canCancel = players.Count > 1 && tank.IsReadyToDepart;
            model.Primary = new ActionModel
            {
                Text = Text.Get(canCancel ? "ui.trade-menu.cancel-ready"
                    : tank.IsFull ? (isNight ? "ui.airlock.go-night" : "ui.airlock.go")
                    : _isPumping && tap ? "ui.airlock.stop-pump"
                    : tap ? "ui.airlock.tap-pump" : "ui.airlock.hold-pump"),
                IsEnabled = verdict.IsOk,
                Reason = Text.Reason(verdict),
                Pressed = canCancel ? CancelReady : tank.IsFull ? Ready : TogglePump,
                PointerHeld = !tank.IsFull && !tap ? StartPump : null,
                PointerReleased = !tank.IsFull && !tap ? StopPump : null,
                Progress = tank.IsFull ? null : PumpedShare
            };
            return model;
        }

        private float PumpedShare()
        {
            var tank = _oxygen.OxygenOf(_player());
            return tank.Amount / tank.Capacity;
        }

        public void StopPump()
        {
            if (!_isPumping)
            {
                return;
            }
            if (_oxygen.OxygenOf(_player()).IsFull)
            {
                _isPumping = false;
                return;
            }
            CancelDeparture();
            Host.Refresh();
        }

        public void CancelDeparture()
        {
            if (_hasDepartureIntent)
            {
                _hasDepartureIntent = false;
                _isPumping = false;
                _requests.Send(new PumpOxygenRequest { DepartWhenFull = true });
            }
        }

        private void CancelReady()
        {
            CancelDeparture();
            Host.Refresh();
        }

        private void Ready()
        {
            _hasDepartureIntent = true;
            _requests.Send(new StartTripRequest());
            Host.Refresh();
        }

        private void StartPump()
        {
            if (_isPumping)
            {
                return;
            }
            _isPumping = true;
            _hasDepartureIntent = true;
            _requests.Send(new PumpOxygenRequest { IsPumping = true, DepartWhenFull = true });
            Host.Refresh();
        }

        private void TogglePump()
        {
            if (_isPumping)
            {
                StopPump();
                return;
            }
            StartPump();
        }

        private void AddSlots(List<ItemModel> slots, IReadOnlyList<string> loadout)
        {
            var target = TargetSlot(loadout);
            for (var slot = 0; slot < loadout.Count; slot++)
            {
                var toolId = loadout[slot];
                var isEmpty = string.IsNullOrEmpty(toolId);
                slots.Add(new ItemModel
                {
                    Id = slot.ToString(),
                    IconId = toolId,
                    Title = isEmpty ? Text.Get("ui.airlock.slot-empty") : Text.Name(toolId),
                    Subtitle = slot == 0 ? Text.Get("ui.airlock.slot-fixed") : null,
                    Value = (slot + 1).ToString(),
                    IsEmpty = isEmpty && slot != target,
                    IsLocked = slot == 0,
                    IsSelected = slot == target
                });
            }
        }

        private void AddSuit(List<ItemModel> lines)
        {
            var stats = _equipment.StatsOf(_player());
            Add(lines, "ui.stat.oxygen", Text.Number(stats.MaxOxygen));
            Add(lines, "ui.stat.cargo", Text.Weight(stats.CargoGrams));
            Add(lines, "ui.stat.speed", Text.Get("ui.speed", Text.Number(stats.MaxSpeed)));
        }

        private void Add(List<ItemModel> lines, string nameKey, string value)
        {
            lines.Add(new ItemModel { Id = nameKey, Title = Text.Get(nameKey), Value = value });
        }

        private StepperModel Bottles()
        {
            var packed = _equipment.BottlesOf(_player());
            var stored = _storage.Count(GameIds.OxygenBottle);
            if (_equipment.MaxBottles == 0 || packed + stored == 0)
            {
                return null;
            }
            return new StepperModel
            {
                Label = Text.Get("ui.airlock.bottles", stored),
                Value = Text.Get("ui.count", packed),
                CanDecrease = packed > 0,
                CanIncrease = packed < _equipment.MaxBottles && packed < stored
            };
        }

        private int TargetSlot(IReadOnlyList<string> loadout)
        {
            if (_slot > 0 && _slot < loadout.Count)
            {
                return _slot;
            }
            for (var slot = 1; slot < loadout.Count; slot++)
            {
                if (string.IsNullOrEmpty(loadout[slot]))
                {
                    return slot;
                }
            }
            return 1;
        }

        private static int IndexOf(IReadOnlyList<string> loadout, string toolId)
        {
            for (var slot = 0; slot < loadout.Count; slot++)
            {
                if (loadout[slot] == toolId)
                {
                    return slot;
                }
            }
            return -1;
        }
    }
}
