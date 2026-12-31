using System;
using System.Collections.Generic;
using System.Globalization;
using Novent.Gameplay.Shared.Common;
using Novent.Gameplay.Shared.Content;
using Novent.Gameplay.Shared.Storage;
using Novent.Gameplay.Shared.Trade;

namespace Novent.Gameplay.Trade
{
    internal sealed class VipCustomers
    {
        private const double TimeEpsilon = 1e-9;
        private const int LinesPerVisitStage = 3;
        private readonly IContentDatabase _content;
        private readonly IStorageAuthority _storage;
        private readonly TradeBalance _balance;
        private TradeSaveData _data;
        private double _visitAt;
        private double _visitUntil;

        public VipCustomers(IContentDatabase content, IStorageAuthority storage, TradeBalance balance, TradeSaveData data)
        {
            _content = content;
            _storage = storage;
            _balance = balance;
            Restore(data);
        }

        public string PendingSceneId => _data.vipSceneId;
        public string VisitingGuestId { get; private set; }
        public string VisitLineId { get; private set; }
        public int ElonkoFlightLaps => _data.elonkoUsedThreeStarSpecimen ? 2 : 1;
        public bool HasTrumboSign => _data.trumbo.step == VipOrderStep.Complete;

        public void Restore(TradeSaveData data)
        {
            _data = data;
            _data.elonko ??= new VipCustomerSaveData();
            _data.trumbo ??= new VipCustomerSaveData();
            // A save file has no null: "no scene" comes back as an empty text, which would keep the crew from sleeping.
            _data.vipSceneId = string.IsNullOrEmpty(_data.vipSceneId) ? null : _data.vipSceneId;
            CloseSession();
        }

        public void StartSession(int worldSeed, SessionState session)
        {
            CloseSession();
            if (!session.IsPortBroken)
            {
                // Web 164 hashes the unsigned world seed and ordinal. This draws from no trade stream.
                var key = FormattableString.Invariant($"{unchecked((uint)worldSeed)}:vip:{_data.sessionsPlayed + 1}");
                uint hash = 0x811c9dc5;
                foreach (var character in key)
                {
                    hash = unchecked((hash ^ character) * 0x01000193);
                }
                var fraction = _balance.VipVisitStartRatio + hash / 4294967296d * _balance.VipVisitRangeRatio;
                _visitAt = session.Duration * fraction - _balance.VipVisitLeadSeconds;
            }
        }

        public void CloseSession()
        {
            _visitAt = double.PositiveInfinity;
            ClearVisit();
        }

        public bool StepVisit(double time, bool hasServicePrompt, int day, bool canVisit)
        {
            if (VisitingGuestId != null)
            {
                if (time >= _visitUntil - TimeEpsilon)
                {
                    ClearVisit();
                }
                return false;
            }
            if (time < _visitAt || hasServicePrompt)
            {
                return false;
            }
            _visitAt = double.PositiveInfinity;
            if (!canVisit || HasSeenScene(day) || PendingSceneId != null)
            {
                return false;
            }

            var ordinal = _data.sessionsPlayed + 1;
            if (BlocksVisit(_data.elonko, VipOrder.Core, ordinal, true)
                || BlocksVisit(_data.trumbo, VipOrder.Sign, ordinal, CanMeetTrumbo(day)))
            {
                return false;
            }
            var elonko = CanVisit(_data.elonko);
            var trumbo = CanVisit(_data.trumbo);
            if (!elonko && !trumbo)
            {
                return false;
            }
            elonko &= !trumbo || _data.elonko.lastVisitSession <= _data.trumbo.lastVisitSession;
            var customer = elonko ? _data.elonko : _data.trumbo;
            var prefix = elonko ? "VO_FIZ_" : "VO_DOB_";
            var stage = customer.step == VipOrderStep.Complete ? "X" : "C";
            var line = customer.visits % LinesPerVisitStage + 1;
            customer.visits++;
            customer.lastVisitSession = ordinal;
            VisitingGuestId = elonko ? VipOrder.Elonko : VipOrder.Trumbo;
            VisitLineId = prefix + stage + line.ToString(CultureInfo.InvariantCulture);
            _visitUntil = time + (elonko ? _balance.VipElonkoVisitSeconds : _balance.VipTrumboVisitSeconds);
            return true;
        }

        public bool QueueScene(int day, bool afterSession, bool hasLinh, bool hasMainScenes, bool canIntroduce = false)
        {
            if (afterSession && canIntroduce)
            {
                if (_data.elonko.step == VipOrderStep.Unmet)
                {
                    _data.elonko.step = VipOrderStep.AwaitingIntroduction;
                }
                if (_data.trumbo.step == VipOrderStep.Unmet && CanMeetTrumbo(day))
                {
                    _data.trumbo.step = VipOrderStep.AwaitingIntroduction;
                }
            }
            if (HasSeenScene(day) || hasMainScenes)
            {
                return false;
            }
            if (PendingSceneId != null)
            {
                return true;
            }
            _data.vipSceneId = SceneFor(_data.elonko, VipOrder.Elonko, VipOrder.Core, afterSession, hasLinh)
                ?? SceneFor(_data.trumbo, VipOrder.Trumbo, VipOrder.Sign, afterSession, hasLinh);
            return PendingSceneId != null;
        }

        public void MarkMainSceneSeen(int day)
        {
            _data.elonko.seenDay = day;
            _data.vipSceneId = null;
        }

        public bool TryFinishScene(string sceneId, int day, out int reputation)
        {
            reputation = 0;
            if (sceneId == null || sceneId != PendingSceneId)
            {
                return false;
            }
            var elonko = sceneId.StartsWith(VipOrder.Elonko, StringComparison.Ordinal);
            var customer = elonko ? _data.elonko : _data.trumbo;
            if (customer.step == VipOrderStep.AwaitingDelivery)
            {
                var itemId = elonko ? VipOrder.Core : VipOrder.Sign;
                var quantity = _storage.Count(itemId);
                if (quantity == 0 || !_storage.TryTake(new[] { new ItemAmount(itemId, quantity) }))
                {
                    return false;
                }
                customer.step = VipOrderStep.Complete;
                _storage.AddTally(elonko ? _balance.VipElonkoTally : _balance.VipTrumboTally);
                reputation = _balance.VipRewardRp;
            }
            else
            {
                customer.step = VipOrderStep.AwaitingCraft;
                customer.metDay = day;
            }
            customer.seenDay = day;
            _data.vipSceneId = null;
            return true;
        }

        public bool IsRecipeUnlocked(string recipeId)
        {
            return VipOrder.IsSpecialRecipe(recipeId) && CustomerOf(recipeId).step == VipOrderStep.AwaitingCraft;
        }

        public MaterialPlan PlanCraft(string recipeId)
        {
            return PlanCraft(recipeId, new List<Specimen>());
        }

        public bool TryCraft(string recipeId)
        {
            if (!IsRecipeUnlocked(recipeId))
            {
                return false;
            }
            var specimens = new List<Specimen>();
            var plan = PlanCraft(recipeId, specimens);
            if (!plan.IsAffordable || !_storage.TryTake(plan.Taken))
            {
                return false;
            }
            for (var i = 0; i < specimens.Count; i++)
            {
                if (!_storage.TryTakeSpecimen(specimens[i].Id, out _))
                {
                    foreach (var item in plan.Taken)
                    {
                        _storage.Add(item.ItemId, item.Quantity);
                    }
                    for (var j = 0; j < i; j++)
                    {
                        _storage.AddSpecimen(specimens[j]);
                    }
                    return false;
                }
            }
            CustomerOf(recipeId).step = VipOrderStep.AwaitingDelivery;
            if (recipeId == VipOrder.Core)
            {
                _data.elonkoUsedThreeStarSpecimen = specimens[0].IsLive && specimens[0].Stars == 3;
            }
            _storage.Add(recipeId, 1);
            return true;
        }

        private MaterialPlan PlanCraft(string recipeId, List<Specimen> selected)
        {
            var recipe = _content.Recipes.Get(recipeId);
            var taken = new List<ItemAmount>();
            var missing = new List<ItemAmount>();
            foreach (var input in recipe.Inputs)
            {
                if (input.ItemId.StartsWith("DL-", StringComparison.Ordinal))
                {
                    SelectSpecimens(recipeId, input, selected);
                    if (selected.Count < input.Quantity)
                    {
                        missing.Add(new ItemAmount(input.ItemId, input.Quantity - selected.Count));
                    }
                    continue;
                }
                var available = Math.Min(input.Quantity, _storage.Count(input.ItemId));
                if (available > 0)
                {
                    taken.Add(new ItemAmount(input.ItemId, available));
                }
                if (available < input.Quantity)
                {
                    missing.Add(new ItemAmount(input.ItemId, input.Quantity - available));
                }
            }
            return new MaterialPlan(taken, Array.Empty<ItemAmount>(), missing);
        }

        private void SelectSpecimens(string recipeId, ItemAmount input, List<Specimen> selected)
        {
            for (var quality = 0; quality <= 3; quality++)
            {
                if (!VipOrder.AcceptsQuality(recipeId, quality))
                {
                    continue;
                }
                foreach (var specimen in _storage.Specimens)
                {
                    if (specimen.SpeciesId == input.ItemId
                        && (quality == 0 ? !specimen.IsLive : specimen.IsLive && specimen.Stars == quality))
                    {
                        selected.Add(specimen);
                        if (selected.Count == input.Quantity)
                        {
                            return;
                        }
                    }
                }
            }
        }

        private VipCustomerSaveData CustomerOf(string recipeId) => recipeId == VipOrder.Core ? _data.elonko : _data.trumbo;

        private bool HasSeenScene(int day) => _data.elonko.seenDay == day || _data.trumbo.seenDay == day;

        private bool CanMeetTrumbo(int day)
        {
            return _data.elonko.step >= VipOrderStep.AwaitingCraft && _data.elonko.metDay != day;
        }

        private static bool CanVisit(VipCustomerSaveData customer)
        {
            return customer.step is VipOrderStep.AwaitingCraft or VipOrderStep.Complete;
        }

        private bool BlocksVisit(VipCustomerSaveData customer, string itemId, int ordinal, bool canMeet)
        {
            return (customer.step == VipOrderStep.Unmet && canMeet)
                || customer.step == VipOrderStep.AwaitingIntroduction
                || (customer.step == VipOrderStep.AwaitingDelivery && _storage.Count(itemId) > 0)
                || (customer.lastVisitSession > 0 && ordinal - customer.lastVisitSession < _balance.VipVisitGap);
        }

        private string SceneFor(VipCustomerSaveData customer, string id, string itemId, bool afterSession, bool canIntroduce)
        {
            if (customer.step == VipOrderStep.AwaitingDelivery && _storage.Count(itemId) > 0)
            {
                return id + "-nhan";
            }
            return customer.step == VipOrderStep.AwaitingIntroduction && canIntroduce
                ? id + (afterSession ? "-gap" : "-loa") : null;
        }

        private void ClearVisit()
        {
            VisitingGuestId = null;
            VisitLineId = null;
        }
    }
}
