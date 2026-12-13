using NUnit.Framework;

namespace RelicStack.Tests
{
    /// The guardian stands still until Aj grazes something, chases while Aj is grazed, and stops after a clean run.
    public sealed class GuardianPursuitTests
    {
        [Test]
        public void GuardianDoesNotMoveWhileAjRunsClean()
        {
            var pursuit = new GuardianPursuit();
            pursuit.Reset(chasing: false);

            Assert.AreEqual(0f, pursuit.Step(10f, 8f, 0.5f));
            Assert.IsFalse(pursuit.Chasing);
        }

        [Test]
        public void AGrazeMakesItStepCloserAndChase()
        {
            var pursuit = new GuardianPursuit();
            pursuit.Reset(chasing: false);

            float closer = pursuit.OnGraze();

            Assert.AreEqual(GameConfig.GuardianCloseGapPerGraze, closer, 0.0001f);
            Assert.IsTrue(pursuit.Chasing);
        }

        [Test]
        public void WhileChasingItMovesFasterThanBaseSpeed()
        {
            var pursuit = new GuardianPursuit();
            pursuit.Reset(chasing: false);
            pursuit.OnGraze();

            float moved = pursuit.Step(0f, 8f, 0.5f);

            Assert.AreEqual(8f * GameConfig.GuardianChaseSpeedFactor * 0.5f, moved, 0.0001f);
        }

        [Test]
        public void ACleanRunStopsTheChase()
        {
            var pursuit = new GuardianPursuit();
            pursuit.Reset(chasing: false);
            pursuit.OnGraze();

            int stepsOfTenMetres = (int)(GameConfig.GuardianStopMeters / 10f);
            for (int i = 0; i < stepsOfTenMetres - 1; i++) pursuit.Step(10f, 8f, 0.5f);
            Assert.IsTrue(pursuit.Chasing, "should still chase just before the clean stretch is complete");

            pursuit.Step(10f, 8f, 0.5f);
            Assert.IsFalse(pursuit.Chasing);
            Assert.AreEqual(0f, pursuit.Step(10f, 8f, 0.5f), "a guardian that stopped chasing should not move");
        }

        [Test]
        public void AnotherGrazeRestartsTheCleanStretch()
        {
            var pursuit = new GuardianPursuit();
            pursuit.Reset(chasing: false);
            pursuit.OnGraze();
            pursuit.Step(GameConfig.GuardianStopMeters - 1f, 8f, 0.5f);

            pursuit.OnGraze();
            pursuit.Step(GameConfig.GuardianStopMeters - 1f, 8f, 0.5f);

            Assert.IsTrue(pursuit.Chasing, "a second graze should reset the clean stretch");
        }
    }
}
