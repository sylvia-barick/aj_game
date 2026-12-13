namespace RelicStack
{
    /// The guardian (the police) chases only after Aj grazes an obstacle. A clean run makes it stop chasing.
    public sealed class GuardianPursuit
    {
        public bool Chasing { get; private set; }

        /// Metres Aj has run since the last graze, while the guardian is chasing.
        public float CleanMeters { get; private set; }

        public void Reset(bool chasing)
        {
            Chasing = chasing;
            CleanMeters = 0f;
        }

        /// Aj grazed an obstacle. Returns how far (metres) the guardian steps closer.
        public float OnGraze()
        {
            Chasing = true;
            CleanMeters = 0f;
            return GameConfig.GuardianCloseGapPerGraze;
        }

        /// Called each frame. runnerMeters is how far Aj moved this frame.
        /// Returns how far (metres) the guardian moves forward this frame.
        public float Step(float runnerMeters, float baseSpeed, float dt)
        {
            if (!Chasing) return 0f;

            CleanMeters += runnerMeters;
            if (CleanMeters >= GameConfig.GuardianStopMeters)
            {
                Chasing = false;
                return 0f;
            }
            return baseSpeed * GameConfig.GuardianChaseSpeedFactor * dt;
        }
    }
}
