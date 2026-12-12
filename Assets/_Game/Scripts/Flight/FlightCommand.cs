namespace SkyVanguard
{
    // Axes range from -1 to +1. Positive pitch pulls up; positive roll/yaw goes right.
    public struct FlightCommand
    {
        public float Pitch, Roll, Yaw, ThrottleChange;
        public bool Brake;
    }
}
