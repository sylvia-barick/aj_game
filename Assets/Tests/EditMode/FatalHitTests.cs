using NUnit.Framework;

namespace RelicStack.Tests
{
    /// An obstacle hit ends the run at once. The stack isn't dropped and no revive is offered.
    public sealed class FatalHitTests
    {
        [Test]
        public void ObstacleHitEndsTheRunAtOnceAndKeepsTheStack()
        {
            RunSession run = RunFactory.NewRun();
            RunFactory.AddRelics(run, RelicType.Idol, 4);

            run.OnFatalHit();

            Assert.IsTrue(run.IsOver, "the run should be over");
            Assert.IsNotNull(run.Result, "the run should have a result");
            Assert.AreEqual(4, run.Carried.Count, "no relics should be dropped");
        }

        [Test]
        public void ShieldStillTakesOneHitAndTheRunGoesOn()
        {
            RunSession run = RunFactory.NewRun();
            RunFactory.AddRelics(run, RelicType.Idol, 2);
            run.UsePowerUp(PowerUpType.Shield);

            HitResult hit = run.OnHit();

            Assert.IsFalse(hit.RunEnded, "the shield should absorb the hit");
            Assert.IsFalse(run.IsOver, "the run should go on");
        }
    }
}
