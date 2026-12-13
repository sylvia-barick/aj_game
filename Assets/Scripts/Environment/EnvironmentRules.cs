namespace RelicStack
{
    /// Sizes shared by the track's collision rules and its 3D visuals. Gameplay and art both read these numbers,
    /// so a fire jet can't look higher than the jump it asks for. EditMode tests check the built prefabs against them.
    public static class EnvironmentRules
    {
        // Track rows
        public const float RowSpacing = 6f;                                  // one row of track, in meters
        public const float PathWidth = RunnerController.LaneWidth * 3f + 2f; // 8: three lanes plus a border each side
        public const float BarWidth = RunnerController.LaneWidth * 3f;       // 6: full-width barriers

        // Lane rock: standing in its lane is a hit, so it must fill that lane
        public const float RockWidth = RunnerController.LaneWidth * 0.9f;    // 1.8
        public const float RockHeight = 1.8f;
        public const float RockDepth = 1f;

        // Fire jets: jump must be above LowBarTop to clear them
        public const float FireTroughHeight = 0.5f;
        public const float LowBarTop = 0.8f;
        // Feet between LowBarTop - LowBarGrazeBand and LowBarTop only touch the flames: a graze, not a full hit
        public const float LowBarGrazeBand = 0.2f;

        // Stone arch: standing hits the lintel, sliding clears it
        public const float HighBarBottom = 1.2f;
        public const float HighBarTop = 2.2f;

        // Temple walls and pillars beside the path. Scenery only, no gameplay effect.
        public const float WallX = 4.6f;
        public const float WallHeight = 1.4f;
        public const float PillarX = 5.6f;
        public const float PillarHeight = 6f;

        // Grass pieces come in a few variants, so the same tufts don't repeat every row
        public const int GrassVariants = 4;

        /// The prefab name for a variant: the base name for variant 0, then the base name plus 1, 2 or 3.
        public static string VariantName(string baseName, int index)
        {
            int v = System.Math.Abs(index) % GrassVariants;
            return v == 0 ? baseName : baseName + v;
        }
    }
}
