using System.Collections.Generic;

namespace RelicStack
{
    public enum AchievementCheck
    {
        Runs, BestStack, BestDistance, BestCombo, LifetimeRelics, LifetimeCleanEscapes,
        LifetimeCloseCalls, LifetimeRecovered, BestDailyStreak, BiomesVisited, RunnersUnlocked
    }

    public sealed class AchievementDef
    {
        public string Id;
        public string Title;
        public AchievementCheck Check;
        public float Target;
        public int RewardCoins;
        public string RewardCosmeticId; // null if none
    }

    public static class AchievementSystem
    {
        public static readonly AchievementDef[] All =
        {
            new AchievementDef { Id = "first_run",    Title = "First steps",                  Check = AchievementCheck.Runs,                 Target = 1,    RewardCoins = 50 },
            new AchievementDef { Id = "stack_25",     Title = "Walking treasury: 25 relics in one run", Check = AchievementCheck.BestStack,   Target = 25,   RewardCoins = 300, RewardCosmeticId = "outfit_gold_trim" },
            new AchievementDef { Id = "dist_2km",     Title = "Survivor: reach 2 km in one run",      Check = AchievementCheck.BestDistance,       Target = 2000, RewardCoins = 150 },
            new AchievementDef { Id = "dist_5km",     Title = "Deep ruins: reach 5 km in one run",    Check = AchievementCheck.BestDistance,       Target = 5000, RewardCoins = 400 },
            new AchievementDef { Id = "combo_20",     Title = "In the zone: combo 20",                Check = AchievementCheck.BestCombo,          Target = 20,   RewardCoins = 200 },
            new AchievementDef { Id = "relics_1000",  Title = "Collector: 1,000 relics",              Check = AchievementCheck.LifetimeRelics,     Target = 1000, RewardCoins = 500, RewardCosmeticId = "trail_dust" },
            new AchievementDef { Id = "clean_500",    Title = "Light feet: 500 clean escapes",        Check = AchievementCheck.LifetimeCleanEscapes, Target = 500, RewardCoins = 300 },
            new AchievementDef { Id = "close_100",    Title = "Nerves of steel: 100 close calls",     Check = AchievementCheck.LifetimeCloseCalls, Target = 100,  RewardCoins = 250 },
            new AchievementDef { Id = "recover_50",   Title = "Second chance: recover 50 relics",     Check = AchievementCheck.LifetimeRecovered,  Target = 50,   RewardCoins = 200 },
            new AchievementDef { Id = "streak_7",     Title = "Devoted: 7-day daily streak",          Check = AchievementCheck.BestDailyStreak,    Target = 7,    RewardCoins = 500, RewardCosmeticId = "relic_crystal" },
            new AchievementDef { Id = "biomes_all",   Title = "Explorer: reach all three biomes",     Check = AchievementCheck.BiomesVisited,      Target = 3,    RewardCoins = 200 },
            new AchievementDef { Id = "runners_all",  Title = "Full roster: unlock every runner",     Check = AchievementCheck.RunnersUnlocked,    Target = 4,    RewardCoins = 300, RewardCosmeticId = "outfit_jungle_scout" },
        };

        public static float Progress(AchievementDef a, PlayerProfile p)
        {
            switch (a.Check)
            {
                case AchievementCheck.Runs: return p.Runs;
                case AchievementCheck.BestStack: return p.BestStack;
                case AchievementCheck.BestDistance: return p.BestDistance;
                case AchievementCheck.BestCombo: return p.BestCombo;
                case AchievementCheck.LifetimeRelics: return p.TotalRelics;
                case AchievementCheck.LifetimeCleanEscapes: return p.TotalCleanEscapes;
                case AchievementCheck.LifetimeCloseCalls: return p.TotalCloseCalls;
                case AchievementCheck.LifetimeRecovered: return p.TotalRecovered;
                case AchievementCheck.BestDailyStreak: return p.BestDailyStreak;
                case AchievementCheck.BiomesVisited: return CountBits(p.BiomesVisitedMask);
                case AchievementCheck.RunnersUnlocked: return p.UnlockedRunnerIds.Count;
                default: return 0f;
            }
        }

        /// Call after each run and each daily claim. Returns the achievements unlocked just now.
        public static List<AchievementDef> CheckAll(PlayerProfile p)
        {
            var unlocked = new List<AchievementDef>();
            foreach (AchievementDef a in All)
            {
                if (p.UnlockedAchievementIds.Contains(a.Id)) continue;
                if (Progress(a, p) < a.Target) continue;

                p.UnlockedAchievementIds.Add(a.Id);
                p.Coins += a.RewardCoins;
                if (!string.IsNullOrEmpty(a.RewardCosmeticId)) p.GrantCosmetic(a.RewardCosmeticId);
                unlocked.Add(a);
            }
            return unlocked;
        }

        private static int CountBits(int mask)
        {
            int count = 0;
            while (mask != 0)
            {
                count += mask & 1;
                mask >>= 1;
            }
            return count;
        }
    }
}
