namespace RelicStack
{
    /// Which power-up a power-up cube turns out to be. Rarer items come up less often. Helium Shoes are the rarest.
    public static class PowerUpSpawns
    {
        private static readonly PowerUpType[] Types =
        {
            PowerUpType.Shield, PowerUpType.Magnet, PowerUpType.Offering,
            PowerUpType.GoldRush, PowerUpType.Freeze, PowerUpType.SuperShoes,
        };

        private static readonly int[] Weights = { 3, 3, 3, 2, 2, 1 };

        public static int TotalWeight
        {
            get
            {
                int total = 0;
                foreach (int w in Weights) total += w;
                return total;
            }
        }

        /// roll is 0 to TotalWeight - 1.
        public static PowerUpType Pick(int roll)
        {
            int left = roll;
            for (int i = 0; i < Types.Length; i++)
            {
                if (left < Weights[i]) return Types[i];
                left -= Weights[i];
            }
            return Types[Types.Length - 1];
        }
    }
}
