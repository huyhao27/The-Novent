namespace Novent.Gameplay.Visuals
{
    /// <summary>Joint angles of the rig in degrees; positive arm and leg values swing forward.</summary>
    public struct CharacterJoints
    {
        public float Lean;
        public float Tilt;
        public float Bob;
        public float LeftArm;
        public float RightArm;
        public float ArmSpread;
        public float LeftLeg;
        public float RightLeg;
    }
}
