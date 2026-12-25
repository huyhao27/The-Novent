using Novent.Gameplay.Shared.Content;

namespace Novent.Gameplay.TripViews
{
    /// <summary>NodeBreakVisual of ThamSoDon.csv.</summary>
    public sealed class NodeBreakNumbers
    {
        public NodeBreakNumbers(IContentDatabase content)
        {
            float Read(string field)
            {
                return content.Number("NodeBreakVisual", "c1", field);
            }

            ShardsMin = (int)Read("ShardCountMin");
            ShardsMax = (int)Read("ShardCountMax");
            CrumbsMin = (int)Read("CrumbCountMin");
            CrumbsMax = (int)Read("CrumbCountMax");
            BurstSeconds = Read("BurstSeconds");
            BurstMin = Read("BurstDistanceMin");
            BurstMax = Read("BurstDistanceMax");
            DriftMin = Read("DriftSpeedMin");
            DriftMax = Read("DriftSpeedMax");
            EndScale = Read("EndScale");
            FadeStartSeconds = Read("FadeStartSeconds");
            LifeSeconds = Read("LifeSeconds");
            CalmLifeSeconds = Read("CalmLifeSeconds");
            FlashSeconds = Read("FlashSeconds");
            MaxShards = (int)Read("MaxShards");
        }

        public int ShardsMin { get; }

        public int ShardsMax { get; }

        public int CrumbsMin { get; }

        public int CrumbsMax { get; }

        public float BurstSeconds { get; }

        /// <summary>u.</summary>
        public float BurstMin { get; }

        public float BurstMax { get; }

        /// <summary>u/s after the burst.</summary>
        public float DriftMin { get; }

        public float DriftMax { get; }

        /// <summary>Size of a shard when it is gone, times its first size.</summary>
        public float EndScale { get; }

        public float FadeStartSeconds { get; }

        public float LifeSeconds { get; }

        /// <summary>Life while motion is reduced and the shards stand still.</summary>
        public float CalmLifeSeconds { get; }

        public float FlashSeconds { get; }

        /// <summary>Shards on screen at once; the oldest go first.</summary>
        public int MaxShards { get; }
    }
}
