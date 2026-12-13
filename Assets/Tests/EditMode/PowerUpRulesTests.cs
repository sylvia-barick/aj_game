using System;
using NUnit.Framework;

namespace RelicStack.Tests
{
    /// The power-up spawn table and what each power-up does to a run.
    public sealed class PowerUpRulesTests
    {
        [Test]
        public void SpawnTableCoversEveryPowerUpAndHeliumShoesAreRarest()
        {
            int[] counts = new int[Enum.GetValues(typeof(PowerUpType)).Length];
            for (int roll = 0; roll < PowerUpSpawns.TotalWeight; roll++)
            {
                counts[(int)PowerUpSpawns.Pick(roll)]++;
            }

            foreach (int count in counts) Assert.Greater(count, 0);
            Assert.Less(counts[(int)PowerUpType.SuperShoes], counts[(int)PowerUpType.Shield]);
            int sum = 0;
            foreach (int count in counts) sum += count;
            Assert.AreEqual(PowerUpSpawns.TotalWeight, sum, "every roll should pick one power-up");
        }

        [Test]
        public void HeliumShoesDoubleTheJumpFor10Seconds()
        {
            RunSession run = RunFactory.NewRun();
            float normal = run.JumpMultiplier;

            run.UsePowerUp(PowerUpType.SuperShoes);
            Assert.AreEqual(normal * GameConfig.SuperShoesJumpFactor, run.JumpMultiplier, 0.0001f);

            run.Tick(GameConfig.SuperShoesDuration - 0.1f);
            Assert.IsTrue(run.SuperShoesActive, "the shoes should still be on just before 10 seconds");

            run.Tick(0.2f);
            Assert.IsFalse(run.SuperShoesActive);
            Assert.AreEqual(normal, run.JumpMultiplier, 0.0001f);
        }

        [Test]
        public void NitrogenFreezeHoldsTheGuardianFor5Seconds()
        {
            RunSession run = RunFactory.NewRun();
            run.UsePowerUp(PowerUpType.Freeze);
            Assert.IsTrue(run.GuardianFrozen);

            run.Tick(GameConfig.GuardianFreezeSeconds - 0.1f);
            Assert.IsTrue(run.GuardianFrozen);

            run.Tick(0.2f);
            Assert.IsFalse(run.GuardianFrozen);
        }

        [Test]
        public void GoldRushDoublesCoinPointsWhileItLasts()
        {
            RunSession plain = RunFactory.NewRun();
            plain.OnRelicCollected(RelicType.Idol, false);
            int plainScore = plain.Score;

            RunSession rush = RunFactory.NewRun();
            rush.UsePowerUp(PowerUpType.GoldRush);
            rush.OnRelicCollected(RelicType.Idol, false);
            Assert.AreEqual(plainScore * GameConfig.GoldRushMultiplier, rush.Score);

            rush.Tick(GameConfig.GoldRushDuration);
            Assert.IsFalse(rush.GoldRushActive);
        }

        [Test]
        public void ActivePowerUpsAreListedWithSecondsLeftOnlyWhileTheyRun()
        {
            RunSession run = RunFactory.NewRun();
            Assert.AreEqual(0, RunHud.ActivePowerUps(run).Length);

            run.UsePowerUp(PowerUpType.SuperShoes);
            run.UsePowerUp(PowerUpType.Freeze);
            Assert.AreEqual(new[] { "Helium Shoes  10s", "Nitrogen Freeze  5s" }, RunHud.ActivePowerUps(run));

            run.Tick(1.5f);
            Assert.AreEqual(new[] { "Helium Shoes  9s", "Nitrogen Freeze  4s" }, RunHud.ActivePowerUps(run));
        }
    }
}
