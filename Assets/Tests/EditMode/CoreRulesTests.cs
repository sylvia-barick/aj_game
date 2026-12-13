using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace RelicStack.Tests
{
    /// Builds runs with explicit numbers, so the tests don't depend on tuning changes.
    internal static class RunFactory
    {
        public static RunnerDef PlainRunner() => new RunnerDef
        {
            Id = "test",
            Name = "Test",
            Active = ActiveAbility.Brace,
            ActiveCooldown = 10f,
        };

        public static RunSession NewRun(RunnerDef runner = null, bool daily = false,
                                        IReadOnlyList<MissionDef> missions = null)
        {
            return new RunSession(runner ?? PlainRunner(), 1u, daily,
                                  missions ?? new List<MissionDef>());
        }

        public static void AddRelics(RunSession run, RelicType type, int count)
        {
            for (int i = 0; i < count; i++) run.OnRelicCollected(type, false);
        }

        public static DateTime Utc(int year, int month, int day) =>
            new DateTime(year, month, day, 12, 0, 0, DateTimeKind.Utc);
    }

    public static class Expect
    {
        public static void Float(float expected, float actual) =>
            Assert.That(actual, Is.EqualTo(expected).Within(0.00001f));
    }

    [TestFixture]
    public sealed class SeededRandomTests
    {
        [Test]
        public void SameSeedGivesSameSequence()
        {
            var a = new SeededRandom(12345u);
            var b = new SeededRandom(12345u);
            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(a.NextUInt(), b.NextUInt());
            }
        }

        [Test]
        public void ZeroSeedStillProducesValues()
        {
            var r = new SeededRandom(0u);
            Assert.AreNotEqual(0u, r.NextUInt());
        }

        [Test]
        public void RangeStaysWithinBounds()
        {
            var r = new SeededRandom(7u);
            for (int i = 0; i < 1000; i++)
            {
                Assert.That(r.Range(3), Is.InRange(0, 2));
            }
        }

        [Test]
        public void HashStringMatchesFnv1aReference()
        {
            Assert.AreEqual(2166136261u, SeededRandom.HashString(""));
            Assert.AreEqual(0xE40C292Cu, SeededRandom.HashString("a"));
        }
    }

    [TestFixture]
    public sealed class BiomeTests
    {
        [TestCase(0f, Biome.Jungle)]
        [TestCase(1999.9f, Biome.Jungle)]
        [TestCase(2000f, Biome.Desert)]
        [TestCase(4499.9f, Biome.Desert)]
        [TestCase(4500f, Biome.Ice)]
        [TestCase(99999f, Biome.Ice)]
        public void BiomeChangesAtThresholds(float meters, Biome expected)
        {
            Assert.AreEqual(expected, BiomeSystem.GetBiome(meters));
        }

        [Test]
        public void RelicValuesMatchDesign()
        {
            Assert.AreEqual(10, BiomeSystem.GetRelic(RelicType.Idol).Points);
            Assert.AreEqual(1, BiomeSystem.GetRelic(RelicType.Idol).Weight);
            Assert.AreEqual(15, BiomeSystem.GetRelic(RelicType.SunDisk).Points);
            Assert.AreEqual(25, BiomeSystem.GetRelic(RelicType.Crystal).Points);
            Assert.AreEqual(2, BiomeSystem.GetRelic(RelicType.Crystal).Weight);
        }
    }

    [TestFixture]
    public sealed class ComboTests
    {
        [Test]
        public void CleanEscapeGivesBasePointsAndBuildsCombo()
        {
            var combo = new ComboSystem();
            Assert.AreEqual(5, combo.OnCleanEscape(false));
            Assert.AreEqual(1, combo.Count);
        }

        [Test]
        public void ComboMultiplierRaisesLaterEscapeBonus()
        {
            var combo = new ComboSystem();
            for (int i = 0; i < 4; i++) combo.OnCleanEscape(false); // count 4 -> x1.2
            Assert.AreEqual(6, combo.OnCleanEscape(false));         // round(5 * 1.2)
        }

        [Test]
        public void CloseCallBuildsComboFaster()
        {
            var combo = new ComboSystem();
            combo.OnCleanEscape(true);
            Assert.AreEqual(2, combo.Count);
        }

        [Test]
        public void MossDoublesCloseCallGain()
        {
            var combo = new ComboSystem();
            combo.OnCleanEscape(true, 2f);
            Assert.AreEqual(4, combo.Count);
        }

        [Test]
        public void HitBreaksComboButKeepsBest()
        {
            var combo = new ComboSystem();
            combo.Surge(12);
            combo.Break();
            Assert.AreEqual(0, combo.Count);
            Assert.AreEqual(12, combo.BestCount);
        }

        [Test]
        public void MultiplierIsCapped()
        {
            var combo = new ComboSystem();
            combo.Surge(500);
            Expect.Float(GameConfig.ComboMultiplierCap, combo.Multiplier);
        }

        [TestCase(4, ComboTier.None)]
        [TestCase(5, ComboTier.Warm)]
        [TestCase(10, ComboTier.Hot)]
        [TestCase(20, ComboTier.Blazing)]
        [TestCase(40, ComboTier.Legendary)]
        public void TiersStartAtThresholds(int count, ComboTier expected)
        {
            var combo = new ComboSystem();
            combo.Surge(count);
            Assert.AreEqual(expected, combo.Tier);
        }
    }

    [TestFixture]
    public sealed class RelicStackTests
    {
        [Test]
        public void FirstRelicIsWorthBasePoints()
        {
            RunSession run = RunFactory.NewRun();
            run.OnRelicCollected(RelicType.Idol, false);
            Assert.AreEqual(10, run.Score);
        }

        [Test]
        public void StackMultiplierRaisesLaterRelicPoints()
        {
            RunSession run = RunFactory.NewRun();
            run.OnRelicCollected(RelicType.Idol, false); // 10 at x1.0
            run.OnRelicCollected(RelicType.Idol, false); // 11 at x1.1
            Assert.AreEqual(21, run.Score);
            Assert.AreEqual(2, run.Carried.Count);
        }

        [Test]
        public void StackMultiplierIsCapped()
        {
            RunSession run = RunFactory.NewRun();
            RunFactory.AddRelics(run, RelicType.Idol, 30);
            Expect.Float(GameConfig.StackMultiplierCap, run.StackMultiplier);
        }

        [Test]
        public void CrystalsWeighMoreThanIdols()
        {
            RunSession run = RunFactory.NewRun();
            run.OnRelicCollected(RelicType.Crystal, false);
            Assert.AreEqual(2, run.StackWeight);
        }

        [Test]
        public void RecoveredRelicsAreCountedSeparately()
        {
            RunSession run = RunFactory.NewRun();
            run.OnRelicCollected(RelicType.Idol, true);
            Assert.AreEqual(1, run.RelicsCollected);
            Assert.AreEqual(1, run.RelicsRecovered);
        }

        [Test]
        public void HeavyStackSlowsTheRunner()
        {
            RunSession run = RunFactory.NewRun(); // no speed bonus, normal weight penalty
            RunFactory.AddRelics(run, RelicType.Idol, 10); // weight 10 x 1.5% = -15%
            Expect.Float(0.85f, run.SpeedMultiplier);
        }

        [Test]
        public void SpeedPenaltyIsCapped()
        {
            RunSession run = RunFactory.NewRun();
            RunFactory.AddRelics(run, RelicType.Idol, 100);
            Expect.Float(0.75f, run.SpeedMultiplier); // cap is -25%
        }

        [Test]
        public void HeavyStackShortensJumps()
        {
            RunSession run = RunFactory.NewRun();
            RunFactory.AddRelics(run, RelicType.Idol, 10); // weight 10 x 2% = -20%
            Expect.Float(0.8f, run.JumpMultiplier);
        }

        [Test]
        public void JumpPenaltyIsCapped()
        {
            RunSession run = RunFactory.NewRun();
            RunFactory.AddRelics(run, RelicType.Idol, 100);
            Expect.Float(0.7f, run.JumpMultiplier); // cap is -30%
        }
    }

    [TestFixture]
    public sealed class RunMovementTests
    {
        [Test]
        public void IceBiomeIsFasterThanJungle()
        {
            RunSession run = RunFactory.NewRun();
            run.AddDistance(4600f);
            Assert.AreEqual(Biome.Ice, run.CurrentBiome);
            Expect.Float(BiomeSystem.Get(Biome.Ice).SpeedMultiplier, run.SpeedMultiplier);
        }

        [Test]
        public void DashSpeedsUpThenWearsOff()
        {
            var runner = new RunnerDef { Id = "dash", Name = "Dash", Active = ActiveAbility.Dash, ActiveCooldown = 10f };
            RunSession run = RunFactory.NewRun(runner);
            Assert.IsTrue(run.TryUseAbility());
            Assert.IsTrue(run.DashActive);
            Expect.Float(1.3f, run.SpeedMultiplier);

            run.Tick(2.5f); // dash lasts 2 seconds
            Assert.IsFalse(run.DashActive);
            Expect.Float(1f, run.SpeedMultiplier);
        }

        [Test]
        public void AbilityHasCooldown()
        {
            RunSession run = RunFactory.NewRun(); // 10 second cooldown
            Assert.IsTrue(run.TryUseAbility());
            Assert.IsFalse(run.TryUseAbility());
            run.Tick(10f);
            Assert.IsTrue(run.TryUseAbility());
        }
    }

    [TestFixture]
    public sealed class HitTests
    {
        [Test]
        public void EmptyStackHitOffersReviveWithoutEndingRun()
        {
            RunSession run = RunFactory.NewRun();
            HitResult hit = run.OnHit();
            Assert.IsTrue(hit.OfferRevive);
            Assert.IsFalse(hit.RunEnded);
            Assert.IsFalse(run.IsOver);
            Assert.AreEqual(1, run.Hits);
        }

        [Test]
        public void HitWithRelicsDropsHalfTheStack()
        {
            RunSession run = RunFactory.NewRun();
            RunFactory.AddRelics(run, RelicType.Idol, 10);
            HitResult hit = run.OnHit();
            Assert.AreEqual(5, hit.Dropped.Count);
            Assert.AreEqual(5, run.Carried.Count);
            Assert.AreEqual(5, run.StackWeight);
            Assert.IsFalse(hit.OfferRevive);
        }

        [Test]
        public void HitWithOneRelicDropsIt()
        {
            RunSession run = RunFactory.NewRun();
            RunFactory.AddRelics(run, RelicType.Idol, 1);
            HitResult hit = run.OnHit();
            Assert.AreEqual(1, hit.Dropped.Count);
            Assert.AreEqual(0, run.Carried.Count);
        }

        [Test]
        public void BraceDropsOnlyOneRelic()
        {
            RunSession run = RunFactory.NewRun(); // Brace runner
            RunFactory.AddRelics(run, RelicType.Idol, 10);
            Assert.IsTrue(run.TryUseAbility());
            Assert.IsTrue(run.BraceArmed);

            HitResult hit = run.OnHit();
            Assert.AreEqual(1, hit.Dropped.Count);
            Assert.AreEqual(9, run.Carried.Count);
            Assert.IsFalse(run.BraceArmed);
        }

        [Test]
        public void ShieldBlocksOneHitWithoutLosingRelics()
        {
            RunSession run = RunFactory.NewRun();
            RunFactory.AddRelics(run, RelicType.Idol, 4);
            run.UsePowerUp(PowerUpType.Shield);

            HitResult blocked = run.OnHit();
            Assert.AreEqual(0, blocked.Dropped.Count);
            Assert.AreEqual(0, run.Hits);
            Assert.AreEqual(4, run.Carried.Count);
            Assert.IsFalse(run.ShieldArmed);

            HitResult real = run.OnHit();
            Assert.AreEqual(2, real.Dropped.Count);
            Assert.AreEqual(1, run.Hits);
        }

        [Test]
        public void HitBreaksComboAndResetsNoHitDistance()
        {
            RunSession run = RunFactory.NewRun();
            run.AddDistance(300f);
            run.OnObstacleCleared(false);
            run.OnHit();
            Assert.AreEqual(0, run.Combo.Count);
            Expect.Float(0f, run.DistanceSinceHit);
            Expect.Float(300f, run.BestDistanceNoHit);
        }

        [Test]
        public void OfferingTradesStackForPoints()
        {
            RunSession run = RunFactory.NewRun();
            RunFactory.AddRelics(run, RelicType.Idol, 10);
            int before = run.Score;

            int given = run.UsePowerUp(PowerUpType.Offering);
            Assert.AreEqual(10, given);
            Assert.AreEqual(0, run.Carried.Count);
            Assert.AreEqual(0, run.StackWeight);
            Assert.AreEqual(before + 100, run.Score); // 10 relics x 10 points
            Assert.IsTrue(run.OfferingBurstActive);
        }
    }

    [TestFixture]
    public sealed class ReviveTests
    {
        [Test]
        public void ReviveGivesFiveSignatureRelicsOfCurrentBiome()
        {
            RunSession run = RunFactory.NewRun();
            run.OnHit(); // empty stack, offer revive
            run.Revive();
            Assert.AreEqual(5, run.Carried.Count);
            Assert.IsTrue(run.Carried.TrueForAll(r => r == RelicType.Idol));
            Assert.AreEqual(5, run.StackWeight);
            Assert.IsFalse(run.CanRevive);
        }

        [Test]
        public void ReviveInIceUsesCrystals()
        {
            RunSession run = RunFactory.NewRun();
            run.AddDistance(4600f);
            run.OnHit();
            run.Revive();
            Assert.IsTrue(run.Carried.TrueForAll(r => r == RelicType.Crystal));
            Assert.AreEqual(10, run.StackWeight); // 5 crystals x weight 2
        }

        [Test]
        public void ReviveOnlyWorksOncePerRun()
        {
            RunSession run = RunFactory.NewRun();
            run.OnHit();
            run.Revive();
            run.Revive();
            Assert.AreEqual(5, run.Carried.Count);
        }

        [Test]
        public void RunEndsWhenStackEmptiesAfterRevive()
        {
            RunSession run = RunFactory.NewRun();
            run.OnHit();   // empty stack, offer revive
            run.Revive();  // 5 relics
            run.OnHit();   // 5 -> 3
            run.OnHit();   // 3 -> 2
            run.OnHit();   // 2 -> 1
            run.OnHit();   // 1 -> 0
            HitResult last = run.OnHit(); // empty, no revive left
            Assert.IsTrue(last.RunEnded);
            Assert.IsTrue(run.IsOver);
        }
    }

    [TestFixture]
    public sealed class RunResultTests
    {
        [Test]
        public void EndRunReportsScoreAndCoins()
        {
            RunSession run = RunFactory.NewRun();
            RunFactory.AddRelics(run, RelicType.Idol, 3); // 10 + 11 + 12 = 33
            run.AddDistance(250f);                        // 250
            run.OnObstacleCleared(false);                 // 5

            RunResult result = run.EndRun();
            Assert.IsTrue(run.IsOver);
            Assert.AreEqual(288, result.Score);
            Assert.AreEqual(3, result.RelicsCollected);
            Assert.AreEqual(3, result.MaxStack);
            Assert.AreEqual(1, result.CleanEscapes);
            Assert.AreEqual(3 + 2, result.CoinsEarned); // relics + 250 m / 100
        }

        [Test]
        public void ActionsAfterTheRunEndAreIgnored()
        {
            RunSession run = RunFactory.NewRun();
            run.EndRun();
            run.OnRelicCollected(RelicType.Idol, false);
            run.AddDistance(100f);
            Assert.AreEqual(0, run.Carried.Count);
            Expect.Float(0f, run.Distance);
        }

        [Test]
        public void CompletedMissionPaysOnNormalRuns()
        {
            var mission = new MissionDef
            {
                Id = "test", Title = "Collect 2", Metric = MissionMetric.RelicsCollected,
                Target = 2, Difficulty = Difficulty.Easy, Reward = 50,
            };
            RunSession run = RunFactory.NewRun(null, false, new[] { mission });
            RunFactory.AddRelics(run, RelicType.Idol, 2);

            RunResult result = run.EndRun();
            Assert.IsTrue(result.Objectives[0].Completed);
            Assert.AreEqual(2 + 50, result.CoinsEarned);
        }

        [Test]
        public void DailyRunsLeaveMissionCoinsToDailySystem()
        {
            var mission = new MissionDef
            {
                Id = "test", Title = "Collect 2", Metric = MissionMetric.RelicsCollected,
                Target = 2, Difficulty = Difficulty.Easy, Reward = 50,
            };
            RunSession run = RunFactory.NewRun(null, true, new[] { mission });
            RunFactory.AddRelics(run, RelicType.Idol, 2);

            RunResult result = run.EndRun();
            Assert.IsTrue(result.Objectives[0].Completed);
            Assert.AreEqual(2, result.CoinsEarned);
        }
    }

    [TestFixture]
    public sealed class MissionAndDailyTests
    {
        private static List<MissionResult> Results(params bool[] completed)
        {
            var list = new List<MissionResult>();
            for (int i = 0; i < completed.Length; i++)
            {
                MissionDef def = MissionSystem.Pool[i];
                list.Add(new MissionResult { Def = def, Progress = completed[i] ? def.Target : 0f });
            }
            return list;
        }

        [Test]
        public void SameSeedPicksSameMissions()
        {
            List<MissionDef> a = MissionSystem.PickOnePerDifficulty(99u);
            List<MissionDef> b = MissionSystem.PickOnePerDifficulty(99u);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(a[i].Id, b[i].Id);
            }
        }

        [Test]
        public void PicksOneMissionOfEachDifficulty()
        {
            List<MissionDef> picks = MissionSystem.PickOnePerDifficulty(5u);
            Assert.AreEqual(Difficulty.Easy, picks[0].Difficulty);
            Assert.AreEqual(Difficulty.Medium, picks[1].Difficulty);
            Assert.AreEqual(Difficulty.Hard, picks[2].Difficulty);
        }

        [Test]
        public void DailyChallengeIsTheSameAllDay()
        {
            DailyChallenge early = DailySystem.BuildFor(new DateTime(2026, 12, 13, 1, 0, 0, DateTimeKind.Utc));
            DailyChallenge late = DailySystem.BuildFor(new DateTime(2026, 12, 13, 23, 0, 0, DateTimeKind.Utc));
            Assert.AreEqual("2026-12-13", early.DateKey);
            Assert.AreEqual(early.TrackSeed, late.TrackSeed);
        }

        [Test]
        public void DailyChallengeChangesTomorrow()
        {
            uint today = DailySystem.BuildFor(RunFactory.Utc(2026, 12, 13)).TrackSeed;
            uint tomorrow = DailySystem.BuildFor(RunFactory.Utc(2026, 12, 14)).TrackSeed;
            Assert.AreNotEqual(today, tomorrow);
        }

        [Test]
        public void ClaimPaysEachObjectiveOnlyOnce()
        {
            PlayerProfile profile = PlayerProfile.NewDefault();
            DateTime day = RunFactory.Utc(2026, 12, 13);
            DailyChallenge today = DailySystem.BuildFor(day);

            int first = DailySystem.ClaimDaily(profile, today, Results(true, true, false), day);
            Assert.AreEqual(2 * GameConfig.DailyObjectiveReward, first);

            int again = DailySystem.ClaimDaily(profile, today, Results(true, true, false), day);
            Assert.AreEqual(0, again);
        }

        [Test]
        public void CompletingAllObjectivesPaysBonusAndStreak()
        {
            PlayerProfile profile = PlayerProfile.NewDefault();
            DateTime day = RunFactory.Utc(2026, 12, 13);
            DailyChallenge today = DailySystem.BuildFor(day);

            int coins = DailySystem.ClaimDaily(profile, today, Results(true, true, true), day);
            // 3 objectives x 50, plus all-complete 200, plus streak 1 x 20
            Assert.AreEqual(150 + 200 + 20, coins);
            Assert.AreEqual(1, profile.DailyStreak);
        }

        [Test]
        public void StreakGrowsOnConsecutiveDays()
        {
            PlayerProfile profile = PlayerProfile.NewDefault();

            DateTime day1 = RunFactory.Utc(2026, 12, 13);
            DailySystem.ClaimDaily(profile, DailySystem.BuildFor(day1), Results(true, true, true), day1);

            DateTime day2 = RunFactory.Utc(2026, 12, 14);
            int coins = DailySystem.ClaimDaily(profile, DailySystem.BuildFor(day2), Results(true, true, true), day2);

            Assert.AreEqual(2, profile.DailyStreak);
            Assert.AreEqual(150 + 200 + 40, coins); // streak 2 x 20
        }
    }

    [TestFixture]
    public sealed class ProfileAndLeaderboardTests
    {
        [Test]
        public void ApplyRunUpdatesLifetimeStatsAndBiomes()
        {
            PlayerProfile profile = PlayerProfile.NewDefault();
            int coinsBefore = profile.Coins;

            RunSession run = RunFactory.NewRun();
            run.AddDistance(4600f); // reaches Ice
            RunFactory.AddRelics(run, RelicType.Idol, 3);
            RunResult result = run.EndRun();

            profile.ApplyRun(result);
            Assert.AreEqual(1, profile.Runs);
            Assert.AreEqual(3, profile.TotalRelics);
            Assert.AreEqual(coinsBefore + result.CoinsEarned, profile.Coins);
            Assert.AreEqual(7, profile.BiomesVisitedMask); // Jungle + Desert + Ice
        }

        [Test]
        public void LeaderboardSortsHighestFirst()
        {
            PlayerProfile profile = PlayerProfile.NewDefault();
            var board = new LocalLeaderboard(profile);
            DateTime now = RunFactory.Utc(2026, 12, 13);

            board.Submit(Boards.AllTimeScore, 300, "wren", now);
            board.Submit(Boards.AllTimeScore, 900, "rook", now);
            board.Submit(Boards.AllTimeScore, 500, "moss", now);

            List<ScoreRecord> top = board.GetTop(Boards.AllTimeScore, 2);
            Assert.AreEqual(2, top.Count);
            Assert.AreEqual(900, top[0].Score);
            Assert.AreEqual(500, top[1].Score);
        }

        [Test]
        public void OldDailyBoardsAreDropped()
        {
            PlayerProfile profile = PlayerProfile.NewDefault();
            var board = new LocalLeaderboard(profile);
            board.Submit(Boards.Daily("2026-12-01"), 100, "wren", RunFactory.Utc(2026, 12, 1));
            board.Submit(Boards.AllTimeScore, 1, "wren", RunFactory.Utc(2026, 12, 13));

            Assert.AreEqual(0, board.GetTop(Boards.Daily("2026-12-01"), 10).Count);
        }

        [Test]
        public void ProfileSurvivesJsonRoundTrip()
        {
            PlayerProfile profile = PlayerProfile.NewDefault();
            profile.Coins = 1234;

            string json = JsonUtility.ToJson(profile);
            PlayerProfile loaded = JsonUtility.FromJson<PlayerProfile>(json);

            Assert.AreEqual(1234, loaded.Coins);
            Assert.AreEqual(profile.SelectedRunnerId, loaded.SelectedRunnerId);
            Assert.AreEqual(profile.UnlockedRunnerIds.Count, loaded.UnlockedRunnerIds.Count);
        }
    }

    [TestFixture]
    public sealed class RunnerRosterTests
    {
        [Test]
        public void StartingRunnerIsFree()
        {
            Assert.AreEqual(0, RunnerRoster.Get("wren").UnlockCost);
        }

        [Test]
        public void UnknownRunnerFallsBackToTheFirst()
        {
            Assert.AreEqual(RunnerRoster.All[0].Id, RunnerRoster.Get("nobody").Id);
        }
    }
}
