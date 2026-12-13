namespace RelicStack
{
    /// Small deterministic RNG (xorshift32). The same seed gives the same sequence on every platform,
    /// which keeps daily runs identical for every player. Don't swap it for System.Random.
    public sealed class SeededRandom
    {
        private uint _state;

        public SeededRandom(uint seed)
        {
            _state = seed == 0 ? 0x9E3779B9u : seed;
        }

        public uint NextUInt()
        {
            uint x = _state;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _state = x;
            return x;
        }

        /// Returns an int in [0, maxExclusive).
        public int Range(int maxExclusive)
        {
            if (maxExclusive <= 0) return 0;
            return (int)(NextUInt() % (uint)maxExclusive);
        }

        /// FNV-1a hash, so a text key (like a date) always turns into the same seed.
        public static uint HashString(string text)
        {
            uint hash = 2166136261u;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= 16777619u;
            }
            return hash;
        }
    }
}
