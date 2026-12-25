namespace Novent.Gameplay.Shared.Stage
{
    /// <summary>A place in the drawing order: sorting order first, render queue second.</summary>
    public readonly struct DrawSlot
    {
        public DrawSlot(int sortingOrder, int queue)
        {
            SortingOrder = sortingOrder;
            Queue = queue;
        }

        public int SortingOrder { get; }

        public int Queue { get; }
    }
}
