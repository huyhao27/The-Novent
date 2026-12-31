namespace Novent.Gameplay.Shared.Common
{
    /// <summary>
    /// A line of player-facing text by key, resolved by IGameText on the machine that shows it. Rules
    /// return keys, never sentences, so wording and language change without touching code.
    /// </summary>
    public readonly struct TextRef
    {
        public TextRef(string key, params object[] args)
        {
            Key = key;
            Args = args;
        }

        public string Key { get; }

        /// <summary>Values for numbered slots or web parameter names in first-use order. An argument may be another TextRef.</summary>
        public object[] Args { get; }

        public bool IsEmpty => string.IsNullOrEmpty(Key);

        public override string ToString()
        {
            return Args == null || Args.Length == 0 ? Key ?? string.Empty : $"{Key}({string.Join(", ", Args)})";
        }
    }
}
