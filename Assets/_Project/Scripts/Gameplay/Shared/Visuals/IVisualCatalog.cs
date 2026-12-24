namespace Novent.Gameplay.Shared.Visuals
{
    /// <summary>Looks up art by game id. Views ask it instead of holding asset references.</summary>
    public interface IVisualCatalog
    {
        /// <summary>
        /// False when the id has no art. A missing state falls back to the id's default state.
        /// </summary>
        bool TryGet(string id, string state, out VisualEntry entry);
    }
}
