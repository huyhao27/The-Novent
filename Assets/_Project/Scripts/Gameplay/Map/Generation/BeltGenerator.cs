using Novent.Gameplay.Map.Data;

namespace Novent.Gameplay.Map.Generation
{
    /// <summary>
    /// Fills the belt for a seed: chunks into cells, loose rocks, then content where a flyer can reach it. Instead of
    /// matching chunk edges it checks with a flood that everything connects, and tries again when it does not.
    /// </summary>
    internal sealed class BeltGenerator
    {
        private const int MaxAttempts = 20;
        private const uint AttemptStep = 0x9E3779B9;

        private readonly BeltData _belt;
        private readonly ClearSpace _clear;

        public BeltGenerator(BeltData belt)
        {
            _belt = belt;
            _clear = new ClearSpace(belt);
        }

        /// <summary>Null when no attempt of the seed works; use the example map then.</summary>
        public BeltPlan Generate(uint seed, string phaseId)
        {
            for (uint attempt = 0; attempt < MaxAttempts; attempt++)
            {
                var random = new Mulberry32(unchecked(seed + attempt * AttemptStep));
                BeltLayout layout = new BeltLayoutStage(_belt, _clear, random).Build();
                if (layout == null)
                {
                    continue;
                }

                BeltPlan plan = new BeltContentStage(_belt, random, layout, phaseId).Build();
                if (plan != null)
                {
                    plan.Attempts = (int)attempt + 1;
                    return plan;
                }
            }

            return null;
        }
    }
}
