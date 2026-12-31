namespace Novent.Gameplay.Shared.Interaction
{
    /// <summary>A hold whose progress is owned by a gameplay service, including partial results.</summary>
    public interface IProgressiveHold
    {
        bool OwnsProgress(in InteractionOption option);
        void BeginHold(IInteractionActor actor, in InteractionOption option);
        float ReadProgress(IInteractionActor actor, in InteractionOption option);
        void EndHold(IInteractionActor actor, in InteractionOption option);
    }
}
