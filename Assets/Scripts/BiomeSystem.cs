namespace RelicStack
{
    public enum Biome { Jungle, Desert, Ice }
    public enum RelicType { Idol, SunDisk, Crystal }

    public readonly struct RelicDef
    {
        public readonly RelicType Type;
        public readonly int Points;
        public readonly int Weight;

        public RelicDef(RelicType type, int points, int weight)
        {
            Type = type;
            Points = points;
            Weight = weight;
        }
    }

    public readonly struct BiomeDef
    {
        public readonly Biome Biome;
        public readonly string Name;
        public readonly float StartMeters;
        public readonly float SpeedMultiplier;
        public readonly float TurnDelaySeconds; // Ice: turns carry momentum
        public readonly RelicType SignatureRelic;
        public readonly string Hazards;         // Unity uses this to pick the obstacle set

        public BiomeDef(Biome biome, string name, float startMeters, float speedMultiplier,
                        float turnDelaySeconds, RelicType signatureRelic, string hazards)
        {
            Biome = biome;
            Name = name;
            StartMeters = startMeters;
            SpeedMultiplier = speedMultiplier;
            TurnDelaySeconds = turnDelaySeconds;
            SignatureRelic = signatureRelic;
            Hazards = hazards;
        }
    }

    public static class BiomeSystem
    {
        /// Index matches the Biome enum order.
        public static readonly BiomeDef[] All =
        {
            new BiomeDef(Biome.Jungle, "Jungle", 0f,    1.00f, 0.00f, RelicType.Idol,    "Vines, fallen logs, rolling stones"),
            new BiomeDef(Biome.Desert, "Desert", 2000f, 1.05f, 0.00f, RelicType.SunDisk, "Sandstorm gusts, stone pillars"),
            new BiomeDef(Biome.Ice,    "Ice",    4500f, 1.10f, 0.15f, RelicType.Crystal, "Slippery turns, ice spikes"),
        };

        public static BiomeDef Get(Biome biome) => All[(int)biome];

        public static Biome GetBiome(float meters)
        {
            Biome result = Biome.Jungle;
            foreach (BiomeDef b in All)
            {
                if (meters >= b.StartMeters) result = b.Biome;
            }
            return result;
        }

        public static RelicDef GetRelic(RelicType type)
        {
            switch (type)
            {
                case RelicType.SunDisk: return new RelicDef(type, 15, 1);
                case RelicType.Crystal: return new RelicDef(type, 25, 2);
                default: return new RelicDef(RelicType.Idol, 10, 1);
            }
        }
    }
}
