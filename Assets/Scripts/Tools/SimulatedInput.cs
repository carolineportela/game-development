namespace SugarRushGirl
{
    public static class SimulatedInput
    {
        public static bool Active { get; set; }
        public static float X { get; set; }
        public static float Y { get; set; }
        public static bool Run { get; set; }

        static bool jumpRequested;

        public static void PressJump() => jumpRequested = true;

        public static bool ConsumeJump()
        {
            bool requested = jumpRequested;
            jumpRequested = false;
            return requested;
        }

        public static void Reset()
        {
            X = Y = 0f;
            Run = false;
            jumpRequested = false;
        }
    }
}
