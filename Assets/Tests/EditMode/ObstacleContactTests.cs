using NUnit.Framework;

namespace RelicStack.Tests
{
    /// A fire trough is a full hit when the feet are well under its top, and only a graze when they just touch the flames.
    public sealed class ObstacleContactTests
    {
        [Test]
        public void FeetOnTheGroundHitTheFireTrough()
        {
            Assert.AreEqual(Contact.Hit, ObstacleContact.Classify(TrackKind.LowBar, true, 0f, 2f));
        }

        [Test]
        public void FeetWellBelowTheTroughTopHit()
        {
            Assert.AreEqual(Contact.Hit, ObstacleContact.Classify(TrackKind.LowBar, true, 0.5f, 2f));
        }

        [Test]
        public void FeetJustUnderTheTroughTopOnlyGrazeTheFlames()
        {
            Assert.AreEqual(Contact.Graze, ObstacleContact.Classify(TrackKind.LowBar, true, 0.7f, 2f));
            Assert.AreEqual(Contact.Graze, ObstacleContact.Classify(TrackKind.LowBar, true, 0.6f, 2f));
        }

        [Test]
        public void JumpingClearlyOverTheFireTroughMisses()
        {
            Assert.AreEqual(Contact.None, ObstacleContact.Classify(TrackKind.LowBar, true, 0.9f, 2f));
        }

        [Test]
        public void StandingUnderTheArchHitsAndSlidingMisses()
        {
            Assert.AreEqual(Contact.Hit, ObstacleContact.Classify(TrackKind.HighBar, true, 0f, 2f));
            Assert.AreEqual(Contact.None, ObstacleContact.Classify(TrackKind.HighBar, true, 0f, 1f));
        }

        [Test]
        public void RockHitsOnlyInItsLane()
        {
            Assert.AreEqual(Contact.Hit, ObstacleContact.Classify(TrackKind.LaneBlock, true, 0f, 2f));
            Assert.AreEqual(Contact.None, ObstacleContact.Classify(TrackKind.LaneBlock, false, 0f, 2f));
        }
    }
}
