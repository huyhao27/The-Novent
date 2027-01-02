using System;
using System.Collections.Generic;
using Novent.Core.Events;
using Novent.Core.Session;
using Novent.Gameplay.Shared.DayCycle;
using Novent.Gameplay.Shared.Events;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    public sealed partial class TradeService
    {
        private readonly HashSet<PlayerId> _ready = new();
        private readonly HashSet<PlayerId> _skipYes = new();
        private MenuLine[] _draft;
        private int _preparationDay;
        private DayPhase _preparationPhase;
        private int _menuRevision;
        private int _skipRevision;
        private bool _isCoopSession;
        private int _previousCrewCount;

        public Func<PlayerId, bool> IsAtStation { get; set; }
        public Func<PlayerId, bool> CanReachBed { get; set; }
        public Func<bool> IsPortScene { get; set; }

        public bool IsCoop => !_net().IsHost || _net().Players.Count > 1;
        public IReadOnlyList<MenuLine> Draft => _draft;
        public int MenuRevision => _menuRevision;
        public int ReadyCount => _ready.Count;
        public int CrewCount => _net().Players.Count;
        public bool IsReady => _ready.Contains(_net().LocalPlayer);
        public int SkipRevision => _skipRevision;
        public bool IsSkipPending => _skipYes.Count > 0;
        public bool HasVotedToSkip => _skipYes.Contains(_net().LocalPlayer);
        public bool IsReadyToSleep => _preparationPhase == DayPhase.Sleep && HasVotedToSkip;

        private bool IsMember(PlayerId player)
        {
            var net = _net();
            if (!net.IsHost)
            {
                return false;
            }
            foreach (var member in net.Players)
            {
                if (member == player)
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsCrewAtStation()
        {
            foreach (var member in _net().Players)
            {
                if (IsAtStation?.Invoke(member) == false)
                {
                    return false;
                }
            }
            return true;
        }

        private bool MayVote(PlayerId sender, int day)
        {
            return IsCoop && IsMember(sender) && day == _day.Day && _day.Phase == DayPhase.Evening
                && !IsRunning && !(IsAway?.Invoke() ?? false) && (IsAtStation?.Invoke(sender) ?? true);
        }

        private void HandleEditMenu(PlayerId sender, EditTradeMenuRequest request)
        {
            if (!MayVote(sender, request.Day) || request.Revision != _menuRevision || !CheckOpen().IsOk
                || NextStage == TradeStage.Tutorial || request.Menu == null)
            {
                return;
            }
            var keys = new HashSet<string>();
            foreach (var line in request.Menu)
            {
                if (line.Quantity <= 0 || !_catalog.TryGet(line.ProductKey, out var product) || !keys.Add(line.ProductKey)
                    || WouldOverflow(line.Quantity, product))
                {
                    return;
                }
            }
            // Empty menus can be edited. A nonempty menu may be over budget, so both players can see the shortage.
            if (request.Menu.Length > 0)
            {
                var verdict = _planner.Plan(request.Menu, NextStage).Verdict;
                if (!verdict.IsOk && verdict.Reason.Key != "trade.menu.missing")
                {
                    return;
                }
            }
            _draft = (MenuLine[])request.Menu.Clone();
            _menuRevision++;
            _ready.Clear();
            PublishPreparation();
        }

        private static bool WouldOverflow(int quantity, TradeProduct product)
        {
            foreach (var input in product.Inputs)
            {
                if ((long)input.Quantity * quantity > int.MaxValue)
                {
                    return true;
                }
            }
            return false;
        }

        private void HandleReady(PlayerId sender, ReadyTradeRequest request)
        {
            if (!MayVote(sender, request.Day) || request.Revision != _menuRevision || IsSkipPending)
            {
                return;
            }
            if (!request.IsReady)
            {
                _ready.Remove(sender);
                PublishPreparation();
                return;
            }
            EnsureDraft();
            if (CheckOpen().IsOk && _planner.Plan(_draft, NextStage).Verdict.IsOk)
            {
                _ready.Add(sender);
                StepPreparation();
                PublishPreparation();
            }
        }

        private void HandleSkipVote(PlayerId sender, VoteSkipEveningRequest request)
        {
            var canVote = request.IsSleep
                ? IsMember(sender) && request.Day == _day.Day && _day.Phase == DayPhase.Sleep
                    && (!request.IsYes || (!IsRunning && _day.CheckSleep().IsOk && CanReachBed?.Invoke(sender) != false))
                : MayVote(sender, request.Day) && _day.CheckSkip().IsOk;
            if (!canVote || (!request.IsSleep && request.Revision != _skipRevision))
            {
                return;
            }
            if (!request.IsYes)
            {
                if (request.IsSleep)
                {
                    if (_preparationPhase == DayPhase.Sleep && _skipYes.Remove(sender))
                    {
                        PublishPreparation();
                    }
                }
                else if (IsSkipPending)
                {
                    _skipYes.Clear();
                    _skipRevision++;
                    PublishPreparation();
                }
                return;
            }
            if (request.IsSleep)
            {
                if (_preparationPhase != DayPhase.Sleep || _preparationDay != _day.Day)
                {
                    ResetPreparation();
                    _preparationDay = _day.Day;
                    _preparationPhase = DayPhase.Sleep;
                }
            }
            else
            {
                EnsureDraft();
            }
            _ready.Clear();
            _skipYes.Add(sender);
            StepPreparation();
            PublishPreparation();
        }

        private void EnsureDraft()
        {
            if (_preparationDay != _day.Day || _preparationPhase != DayPhase.Evening)
            {
                ResetPreparation();
                _preparationDay = _day.Day;
                _preparationPhase = DayPhase.Evening;
            }
            if (_draft != null)
            {
                return;
            }
            var portions = NextStage == TradeStage.Tutorial ? 1
                : NextStage == TradeStage.Temporary ? SuggestedPortions : 0;
            _draft = portions > 0 ? new[] { new MenuLine { ProductKey = _balance.TutorialProduct, Quantity = portions } }
                : Array.Empty<MenuLine>();
        }

        private void StepPreparation()
        {
            var isSleep = _day.Phase == DayPhase.Sleep;
            if (_session != null || (isSleep ? _preparationPhase != DayPhase.Sleep || _preparationDay != _day.Day
                : _day.Phase != DayPhase.Evening))
            {
                if (_draft != null || IsSkipPending)
                {
                    ResetPreparation();
                }
                return;
            }
            if (isSleep ? !IsSkipPending : !IsCoop && _ready.Count == 0 && !IsSkipPending)
            {
                return;
            }
            if (!isSleep)
            {
                EnsureDraft();
            }
            var removedReady = _ready.RemoveWhere(player => !IsMember(player));
            var removedSkip = _skipYes.RemoveWhere(player => !IsMember(player)
                || isSleep && CanReachBed?.Invoke(player) == false);
            if (removedSkip > 0 && !IsSkipPending)
            {
                _skipRevision++;
            }
            if (removedReady > 0 || removedSkip > 0 || _previousCrewCount != CrewCount)
            {
                _previousCrewCount = CrewCount;
                PublishPreparation();
            }

            var count = CrewCount;
            if (count == 0 || !IsCrewAtStation())
            {
                return;
            }
            if (_skipYes.Count == count && (isSleep ? _day.CheckSleep() : _day.CheckSkip()).IsOk && !IsRunning)
            {
                ResetPreparation();
                if (isSleep)
                {
                    _day.CompleteSleep();
                }
                else
                {
                    _day.CompletePhase();
                }
            }
            else if (!isSleep && _ready.Count == count)
            {
                if (!TryOpen(_draft))
                {
                    _menuRevision++;
                    _ready.Clear();
                    PublishPreparation();
                }
                else
                {
                    ResetPreparation();
                }
            }
        }

        private void ResetPreparation()
        {
            _draft = null;
            _ready.Clear();
            _skipYes.Clear();
            _menuRevision++;
            _skipRevision++;
            PublishPreparation();
        }

        private static void PublishPreparation() => EventBus<TradePreparationChangedEvent>.Publish(new TradePreparationChangedEvent());
    }
}
