using UnityEngine;

namespace Novent.Gameplay.TripViews
{
    /// <summary>Lets the shadow of one thing fade over from what it fell on to what it falls on now.</summary>
    public sealed class ReceiverBlend
    {
        private bool _isKnown;

        public ShadowReceiver Now { get; private set; }

        /// <summary>0–1.</summary>
        public float NowWeight { get; private set; }

        public ShadowReceiver Before { get; private set; }

        public float BeforeWeight => 1f - NowWeight;

        public void Step(in ShadowReceiver receiver, float deltaTime, float seconds)
        {
            if (!_isKnown)
            {
                _isKnown = true;
                NowWeight = 1f;
            }
            else if (!receiver.Equals(Now))
            {
                Before = Now;
                NowWeight = 0f;
            }

            Now = receiver;
            NowWeight = seconds > 0f ? Mathf.Min(1f, NowWeight + deltaTime / seconds) : 1f;
        }
    }
}
