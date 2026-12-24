namespace Novent.Gameplay.Shared.Common
{
    /// <summary>Player-facing text by key, from Content/Text/*.csv.</summary>
    public interface IGameText
    {
        /// <summary>The text, or the key itself when it is missing, so a gap is visible instead of silent.</summary>
        string Get(string key, params object[] args);

        string Get(TextRef text);

        bool Has(string key);
    }
}
