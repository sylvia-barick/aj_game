using System.Collections.Generic;

namespace RelicStack
{
    public enum Difficulty { Easy, Medium, Hard }

    public enum MissionMetric
    {
        RelicsCollected, CleanEscapes, CloseCalls, Distance, DistanceNoHit,
        MaxStack, MaxCombo, RelicsRecovered, MagnetUses, ShieldUses, OfferingUses
    }

    public sealed class MissionDef
    {
        public string Id;
        public string Title;
        public MissionMetric Metric;
        public float Target;
        public Difficulty Difficulty;
        public int Reward;
    }

    public sealed class MissionResult
    {
        public MissionDef Def;
        public float Progress;
        public bool Completed => Progress >= Def.Target;
    }

    public static class MissionSystem
    {
        public static readonly MissionDef[] Pool =
        {
            new MissionDef { Id = "clean_10",  Title = "Make 10 clean escapes",      Metric = MissionMetric.CleanEscapes,    Target = 10,   Difficulty = Difficulty.Easy,   Reward = 50 },
            new MissionDef { Id = "dist_1000", Title = "Run 1,000 m",               Metric = MissionMetric.Distance,        Target = 1000, Difficulty = Difficulty.Easy,   Reward = 50 },
            new MissionDef { Id = "magnet_1",  Title = "Use Magnet once",           Metric = MissionMetric.MagnetUses,      Target = 1,    Difficulty = Difficulty.Easy,   Reward = 50 },
            new MissionDef { Id = "shield_1",  Title = "Use Shield once",           Metric = MissionMetric.ShieldUses,      Target = 1,    Difficulty = Difficulty.Easy,   Reward = 50 },
            new MissionDef { Id = "relics_15", Title = "Collect 15 relics",         Metric = MissionMetric.RelicsCollected, Target = 15,   Difficulty = Difficulty.Medium, Reward = 100 },
            new MissionDef { Id = "close_3",   Title = "Get 3 close calls",         Metric = MissionMetric.CloseCalls,      Target = 3,    Difficulty = Difficulty.Medium, Reward = 100 },
            new MissionDef { Id = "nohit_500", Title = "Run 500 m without a hit",   Metric = MissionMetric.DistanceNoHit,   Target = 500,  Difficulty = Difficulty.Medium, Reward = 100 },
            new MissionDef { Id = "recover_3", Title = "Recover 3 dropped relics",  Metric = MissionMetric.RelicsRecovered, Target = 3,    Difficulty = Difficulty.Medium, Reward = 100 },
            new MissionDef { Id = "offer_1",   Title = "Use Offering once",         Metric = MissionMetric.OfferingUses,    Target = 1,    Difficulty = Difficulty.Medium, Reward = 100 },
            new MissionDef { Id = "stack_20",  Title = "Reach a 20-relic stack",    Metric = MissionMetric.MaxStack,        Target = 20,   Difficulty = Difficulty.Hard,   Reward = 200 },
            new MissionDef { Id = "combo_20",  Title = "Reach combo 20",            Metric = MissionMetric.MaxCombo,        Target = 20,   Difficulty = Difficulty.Hard,   Reward = 200 },
            new MissionDef { Id = "dist_2500", Title = "Run 2,500 m",               Metric = MissionMetric.Distance,        Target = 2500, Difficulty = Difficulty.Hard,   Reward = 200 },
        };

        /// One mission per difficulty, chosen by seed. The same seed gives the same missions.
        public static List<MissionDef> PickOnePerDifficulty(uint seed)
        {
            var rng = new SeededRandom(seed);
            var picked = new List<MissionDef>(3);
            foreach (Difficulty d in new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard })
            {
                var bucket = new List<MissionDef>();
                foreach (MissionDef m in Pool)
                {
                    if (m.Difficulty == d) bucket.Add(m);
                }
                picked.Add(bucket[rng.Range(bucket.Count)]);
            }
            return picked;
        }

        public static float ProgressOf(MissionDef m, RunSession run)
        {
            switch (m.Metric)
            {
                case MissionMetric.RelicsCollected: return run.RelicsCollected;
                case MissionMetric.CleanEscapes: return run.CleanEscapes;
                case MissionMetric.CloseCalls: return run.CloseCalls;
                case MissionMetric.Distance: return run.Distance;
                case MissionMetric.DistanceNoHit: return run.BestDistanceNoHit;
                case MissionMetric.MaxStack: return run.MaxStack;
                case MissionMetric.MaxCombo: return run.MaxCombo;
                case MissionMetric.RelicsRecovered: return run.RelicsRecovered;
                case MissionMetric.MagnetUses: return run.MagnetUses;
                case MissionMetric.ShieldUses: return run.ShieldUses;
                case MissionMetric.OfferingUses: return run.OfferingUses;
                default: return 0f;
            }
        }

        public static List<MissionResult> Evaluate(RunSession run, IReadOnlyList<MissionDef> missions)
        {
            var results = new List<MissionResult>(missions.Count);
            foreach (MissionDef m in missions)
            {
                results.Add(new MissionResult { Def = m, Progress = ProgressOf(m, run) });
            }
            return results;
        }
    }
}
