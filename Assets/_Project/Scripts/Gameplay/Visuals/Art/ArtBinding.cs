namespace Novent.Gameplay.Visuals.Art
{
    /// <summary>Says that one picture is the art of an id in a state.</summary>
    public readonly struct ArtBinding
    {
        public ArtBinding(string id, string state, ArtRole role, ArtRow row)
        {
            Id = id;
            State = state;
            Role = role;
            Row = row;
        }

        public string Id { get; }

        public string State { get; }

        public ArtRole Role { get; }

        public ArtRow Row { get; }
    }
}
