using NUnit.Framework;

namespace RelicStack.Tests
{
    /// The run starts slow, holds through a warm-up, then climbs a little every second.
    [TestFixture]
    public class PaceTests
    {
        [Test]
        public void RunStartsAtLeastAsFastAsBefore()
        {
            Expect.Float(GameConfig.SpeedStart, RunSession.BaseSpeedAt(0f));
            Assert.GreaterOrEqual(GameConfig.SpeedStart, 8f); // the old start speed was 8 m/s
        }

        [Test]
        public void SpeedHoldsDuringTheWarmup()
        {
            Expect.Float(GameConfig.SpeedStart, RunSession.BaseSpeedAt(GameConfig.SpeedWarmupSeconds * 0.5f));
            Expect.Float(GameConfig.SpeedStart, RunSession.BaseSpeedAt(GameConfig.SpeedWarmupSeconds));
        }

        [Test]
        public void SpeedClimbsGentlyAfterTheWarmup()
        {
            float warmupEnd = GameConfig.SpeedWarmupSeconds;
            float tenSecondsIn = RunSession.BaseSpeedAt(warmupEnd + 10f);
            Expect.Float(GameConfig.SpeedStart + 10f * GameConfig.SpeedRampPerSecond, tenSecondsIn);
            Assert.Less(tenSecondsIn - GameConfig.SpeedStart, 1f); // under 1 m/s in the first 10 s of climbing
        }

        [Test]
        public void SpeedNeverDropsAndStopsAtTheCap()
        {
            float previous = 0f;
            for (float t = 0f; t <= 600f; t += 0.5f)
            {
                float speed = RunSession.BaseSpeedAt(t);
                Assert.GreaterOrEqual(speed, previous);
                Assert.LessOrEqual(speed, GameConfig.SpeedMax);
                previous = speed;
            }
            Expect.Float(GameConfig.SpeedMax, RunSession.BaseSpeedAt(600f));
        }

        [Test]
        public void RunClockCountsOnlyTickedTime()
        {
            RunSession run = RunFactory.NewRun();
            run.Tick(1.5f);
            run.AddDistance(10f); // distance does not move the clock
            Expect.Float(1.5f, run.RunSeconds);
        }
    }
}
