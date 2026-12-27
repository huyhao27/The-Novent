namespace Novent.Gameplay.Shared.Story
{
    /// <summary>What the people of the station say when a player walks up to them. Per machine, never saved.</summary>
    public interface ISmallTalk
    {
        /// <summary>
        /// Line id, also the text key after "line.". Fits how far the crew is and is not the line this
        /// person said last while another one fits. Null = nothing to say.
        /// </summary>
        string NextLine(string residentId);
    }
}
