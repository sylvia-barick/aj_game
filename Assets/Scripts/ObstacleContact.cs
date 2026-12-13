namespace RelicStack
{
    /// How the runner's body meets an obstacle: missed, grazed (touched the edge, the run goes on) or hit (the run ends).
    public enum Contact { None, Graze, Hit }

    /// The collision rule for one obstacle, checked each frame the runner overlaps it.
    public static class ObstacleContact
    {
        public static Contact Classify(TrackKind kind, bool inLane, float y, float height)
        {
            switch (kind)
            {
                case TrackKind.LaneBlock:
                    return inLane ? Contact.Hit : Contact.None;

                case TrackKind.LowBar:
                    // Feet well below the trough top hit the fire. Feet just under the top only touch the flames.
                    if (y < EnvironmentRules.LowBarTop - EnvironmentRules.LowBarGrazeBand) return Contact.Hit;
                    return y < EnvironmentRules.LowBarTop ? Contact.Graze : Contact.None;

                case TrackKind.HighBar:
                    return y + height > EnvironmentRules.HighBarBottom ? Contact.Hit : Contact.None;

                default:
                    return Contact.None;
            }
        }
    }
}
