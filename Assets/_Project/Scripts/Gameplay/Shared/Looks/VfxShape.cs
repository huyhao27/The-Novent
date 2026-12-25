namespace Novent.Gameplay.Shared.Looks
{
    /// <summary>The Shape column of VfxProfile.csv.</summary>
    public enum VfxShape
    {
        /// <summary>A name the code does not know yet; nothing is drawn.</summary>
        Unknown = 0,

        // Loose bits.
        Spark, Shard, Glint, Crystal, Puff, Ring, Ghost, Drop, Rim, Fog, Blast, Wave, Plate, Piece, Claw,

        // Drawn between two points.
        Bullet, Helix, Dart, Beam, Cut, CutArc, Hex, Jet, Mark, Fork, Arc, Pulse, Item, Orb, Lash,

        // Act on the whole picture.
        Hold, Shake
    }
}
