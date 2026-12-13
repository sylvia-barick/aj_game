namespace RelicStack
{
    public enum ComboTier { None, Warm, Hot, Blazing, Legendary }

    /// Clean escapes build the combo. A hit breaks it. Nothing decays over time.
    public sealed class ComboSystem
    {
        public int Count { get; private set; }
        public int BestCount { get; private set; }

        public float Multiplier =>
            System.Math.Min(GameConfig.ComboMultiplierCap, 1f + Count * GameConfig.ComboMultiplierPerStep);

        public ComboTier Tier
        {
            get
            {
                if (Count >= 40) return ComboTier.Legendary;
                if (Count >= 20) return ComboTier.Blazing;
                if (Count >= 10) return ComboTier.Hot;
                if (Count >= 5) return ComboTier.Warm;
                return ComboTier.None;
            }
        }

        /// Returns the bonus points for this escape, using the multiplier from before the escape.
        /// closeCallGainMultiplier is 2 for the Moss runner.
        public int OnCleanEscape(bool closeCall, float closeCallGainMultiplier = 1f)
        {
            int basePoints = closeCall ? GameConfig.CloseCallBonusPoints : GameConfig.EscapeBonusPoints;
            int points = System.Math.Max(1, (int)System.Math.Round(basePoints * Multiplier));

            int gain = closeCall
                ? (int)System.Math.Round(GameConfig.CloseCallComboGain * closeCallGainMultiplier)
                : GameConfig.CleanEscapeComboGain;
            Add(gain);
            return points;
        }

        /// Moss's active ability.
        public void Surge(int amount) => Add(amount);

        public void Break() => Count = 0;

        private void Add(int amount)
        {
            Count += amount;
            if (Count > BestCount) BestCount = Count;
        }
    }
}
