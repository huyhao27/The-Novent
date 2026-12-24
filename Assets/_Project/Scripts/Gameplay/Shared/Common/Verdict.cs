namespace Novent.Gameplay.Shared.Common
{
    /// <summary>Whether an action is allowed now and, when it is not, the reason to show the player.</summary>
    public readonly struct Verdict
    {
        public static readonly Verdict Ok = new(true, default);

        private Verdict(bool isOk, TextRef reason)
        {
            IsOk = isOk;
            Reason = reason;
        }

        public bool IsOk { get; }

        public TextRef Reason { get; }

        public static Verdict No(string reasonKey, params object[] args)
        {
            return new Verdict(false, new TextRef(reasonKey, args));
        }
    }
}
