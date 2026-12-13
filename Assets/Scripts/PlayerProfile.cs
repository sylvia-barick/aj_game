using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace RelicStack
{
    /// Everything saved between sessions. Only public fields, lists and simple types, so Unity's JsonUtility can save it.
    [Serializable]
    public sealed class PlayerProfile
    {
        public int Version = 1;
        public int Coins;

        // Runners and biomes
        public string SelectedRunnerId = "wren";
        public List<string> UnlockedRunnerIds = new List<string> { "wren" };
        public int BiomesVisitedMask; // bit 0 = Jungle, bit 1 = Desert, bit 2 = Ice

        // Cosmetics
        public List<string> OwnedCosmeticIds = new List<string>();
        public string EquippedOutfitId = "outfit_explorer";
        public string EquippedRelicSkinId = "relic_idol";
        public string EquippedTrailId = ""; // empty = no trail

        // Achievements
        public List<string> UnlockedAchievementIds = new List<string>();

        // Lifetime stats
        public int Runs;
        public int TotalRelics;
        public int TotalRecovered;
        public int TotalCleanEscapes;
        public int TotalCloseCalls;
        public float BestDistance;
        public int BestStack;
        public int BestCombo;
        public int BestScore;

        // Daily challenges
        public string LastDailyStreakDate = "";
        public int DailyStreak;
        public int BestDailyStreak;
        public string DailyClaimedDateKey = "";
        public int DailyClaimedMask;

        // Local leaderboards
        public List<ScoreRecord> Scores = new List<ScoreRecord>();

        public static PlayerProfile NewDefault()
        {
            var p = new PlayerProfile();
            foreach (CosmeticDef c in CosmeticsCatalog.All)
            {
                if (c.Source == CosmeticSource.Default) p.OwnedCosmeticIds.Add(c.Id);
            }
            return p;
        }

        public bool IsRunnerUnlocked(string id) => UnlockedRunnerIds.Contains(id);

        public bool IsCosmeticOwned(string id) => OwnedCosmeticIds.Contains(id);

        public void GrantCosmetic(string id)
        {
            if (!IsCosmeticOwned(id)) OwnedCosmeticIds.Add(id);
        }

        public bool TryUnlockRunner(RunnerDef r)
        {
            if (IsRunnerUnlocked(r.Id) || Coins < r.UnlockCost) return false;
            Coins -= r.UnlockCost;
            UnlockedRunnerIds.Add(r.Id);
            return true;
        }

        public bool TryBuyCosmetic(CosmeticDef c)
        {
            if (c.Source != CosmeticSource.Shop || IsCosmeticOwned(c.Id) || Coins < c.Price) return false;
            Coins -= c.Price;
            OwnedCosmeticIds.Add(c.Id);
            return true;
        }

        public bool Equip(CosmeticDef c)
        {
            if (c == null || !IsCosmeticOwned(c.Id)) return false;
            switch (c.Type)
            {
                case CosmeticType.Outfit: EquippedOutfitId = c.Id; break;
                case CosmeticType.RelicSkin: EquippedRelicSkinId = c.Id; break;
                case CosmeticType.Trail: EquippedTrailId = c.Id; break;
            }
            return true;
        }

        /// Updates lifetime stats from a finished run. Call once per run, then AchievementSystem.CheckAll.
        public void ApplyRun(RunResult r)
        {
            Runs++;
            Coins += r.CoinsEarned;
            TotalRelics += r.RelicsCollected;
            TotalRecovered += r.RelicsRecovered;
            TotalCleanEscapes += r.CleanEscapes;
            TotalCloseCalls += r.CloseCalls;
            BestDistance = Math.Max(BestDistance, r.Distance);
            BestStack = Math.Max(BestStack, r.MaxStack);
            BestCombo = Math.Max(BestCombo, r.MaxCombo);
            BestScore = Math.Max(BestScore, r.Score);

            // Passing through a biome counts as visiting it, so mark every biome up to the highest one.
            for (int i = 0; i <= (int)r.HighestBiome; i++)
            {
                BiomesVisitedMask |= 1 << i;
            }
        }
    }

    /// Saves and loads the profile as JSON in the app's persistent data folder.
    public static class ProfileStore
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "profile.json");

        public static PlayerProfile Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    PlayerProfile p = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(SavePath));
                    if (p != null) return p;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("Profile load failed, starting a new profile: " + e.Message);
            }
            return PlayerProfile.NewDefault();
        }

        public static void Save(PlayerProfile p)
        {
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(p, true));
            }
            catch (Exception e)
            {
                Debug.LogError("Profile save failed: " + e.Message);
            }
        }
    }
}
