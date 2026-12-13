using System;
using System.Collections.Generic;
using System.Globalization;

namespace RelicStack
{
    public sealed class DailyChallenge
    {
        public string DateKey;              // "2026-12-13" (UTC)
        public uint TrackSeed;              // same temple for every player today
        public List<MissionDef> Objectives; // one per difficulty
    }

    public static class DailySystem
    {
        public static string DateKeyUtc(DateTime utcNow) =>
            utcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// The same for every player on the same UTC date.
        public static DailyChallenge BuildFor(DateTime utcNow)
        {
            string key = DateKeyUtc(utcNow);
            uint seed = SeededRandom.HashString("relic-daily-" + key);
            return new DailyChallenge
            {
                DateKey = key,
                TrackSeed = seed,
                Objectives = MissionSystem.PickOnePerDifficulty(seed ^ 0xA5A5A5A5u),
            };
        }

        /// Call after a Daily Run ends. Pays for newly completed objectives, updates the streak,
        /// and pays the all-complete bonus once per day. Returns the coins earned.
        public static int ClaimDaily(PlayerProfile p, DailyChallenge today,
                                     IReadOnlyList<MissionResult> results, DateTime utcNow)
        {
            if (p.DailyClaimedDateKey != today.DateKey)
            {
                p.DailyClaimedDateKey = today.DateKey;
                p.DailyClaimedMask = 0;
            }

            int before = p.DailyClaimedMask;
            int coins = 0;
            for (int i = 0; i < results.Count; i++)
            {
                int bit = 1 << i;
                if (results[i].Completed && (p.DailyClaimedMask & bit) == 0)
                {
                    p.DailyClaimedMask |= bit;
                    coins += GameConfig.DailyObjectiveReward;
                }
            }
            if (p.DailyClaimedMask == before) return 0;

            // The first claim of the day counts toward the streak.
            if (p.LastDailyStreakDate != today.DateKey)
            {
                string yesterday = DateKeyUtc(utcNow.AddDays(-1));
                p.DailyStreak = p.LastDailyStreakDate == yesterday ? p.DailyStreak + 1 : 1;
                p.LastDailyStreakDate = today.DateKey;
                p.BestDailyStreak = Math.Max(p.BestDailyStreak, p.DailyStreak);
            }

            int fullMask = (1 << results.Count) - 1;
            if (before != fullMask && p.DailyClaimedMask == fullMask)
            {
                coins += GameConfig.DailyAllCompleteBonus
                       + Math.Min(p.DailyStreak, GameConfig.DailyStreakBonusMaxDays) * GameConfig.DailyStreakBonusPerDay;
            }
            return coins;
        }
    }
}
