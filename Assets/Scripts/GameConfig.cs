namespace RelicStack
{
    /// All tuning numbers in one place. Move these to a ScriptableObject once you tweak them often.
    public static class GameConfig
    {
        // Scoring
        public const int DistancePointsPerMeter = 1;
        public const float StackMultiplierPerRelic = 0.10f; // multiplier = 1 + relics * this
        public const float StackMultiplierCap = 3.0f;
        public const float ComboMultiplierPerStep = 0.05f;  // multiplier = 1 + combo * this
        public const float ComboMultiplierCap = 2.0f;
        public const int EscapeBonusPoints = 5;             // multiplied by the combo multiplier
        public const int CloseCallBonusPoints = 10;         // multiplied by the combo multiplier
        public const int OfferingPointsPerRelic = 10;

        // Combo gain
        public const int CleanEscapeComboGain = 1;
        public const int CloseCallComboGain = 2;

        // Run pace. Starts slow, holds through a warm-up, then climbs a little every second.
        public const float SpeedStart = 9f;             // meters per second at the start
        public const float SpeedWarmupSeconds = 5f;     // held at the start speed for this long
        public const float SpeedRampPerSecond = 0.08f;  // gained per second after the warm-up
        public const float SpeedMax = 14f;              // the cap, same as the old top speed

        // Stack penalties, applied to total relic weight before runner tolerance
        public const float SpeedPenaltyPerWeight = 0.015f;
        public const float SpeedPenaltyCap = 0.25f;
        public const float JumpPenaltyPerWeight = 0.02f;
        public const float JumpPenaltyCap = 0.30f;

        // Hits and recovery
        public const float DroppedRelicLifetime = 3f; // seconds dropped relics stay on the path (Unity side)
        public const int ReviveRelics = 5;

        // Power-ups
        public const float SuperShoesDuration = 10f;   // Helium Shoes: higher jumps for this many seconds
        public const float SuperShoesJumpFactor = 2f;  // jump height multiplier while the shoes are on
        public const float GuardianFreezeSeconds = 5f; // Nitrogen Freeze: the guardian stands still this long
        public const float GoldRushDuration = 10f;     // Gold Rush: coins score more for this many seconds
        public const int GoldRushMultiplier = 2;

        // Guardian (the chaser). It only moves after Aj grazes an obstacle.
        public const float GuardianCloseGapPerGraze = 2.5f; // metres it steps closer after a graze
        public const float GuardianChaseSpeedFactor = 1.1f; // while chasing, it moves this much faster than base speed
        public const float GuardianStopMeters = 80f;        // clean metres after the last graze before it stops chasing

        // Daily challenges
        public const int DailyObjectiveReward = 50;
        public const int DailyAllCompleteBonus = 200;
        public const int DailyStreakBonusPerDay = 20;
        public const int DailyStreakBonusMaxDays = 7;

        // Leaderboards
        public const int MaxScoresPerBoard = 50;
        public const int DailyBoardKeepDays = 7;
    }
}
