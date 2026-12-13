using NUnit.Framework;
using UnityEngine;

namespace RelicStack.Tests
{
    [TestFixture]
    public class InputRulesTests
    {
        [Test]
        public void QuickTapWithoutMovementIsATap()
        {
            Assert.IsTrue(InputRules.IsTap(Vector2.zero, 0.1f));
        }

        [Test]
        public void SwipeIsNotATap()
        {
            Assert.IsFalse(InputRules.IsTap(new Vector2(120f, 0f), 0.1f));
        }

        [Test]
        public void SlowPressIsNotATap()
        {
            Assert.IsFalse(InputRules.IsTap(Vector2.zero, 1f));
        }

        [Test]
        public void StickPushFiresOnceUntilItReturnsToCentre()
        {
            var stick = new FlickDetector();
            Assert.AreEqual(FlickDirection.Right, stick.Step(new Vector2(0.9f, 0f)));
            Assert.AreEqual(FlickDirection.None, stick.Step(new Vector2(0.95f, 0f))); // still held over
            Assert.AreEqual(FlickDirection.None, stick.Step(new Vector2(0.1f, 0f)));  // back to centre
            Assert.AreEqual(FlickDirection.Left, stick.Step(new Vector2(-0.9f, 0f)));
        }

        [Test]
        public void SmallNudgeDoesNotFire()
        {
            var stick = new FlickDetector();
            Assert.AreEqual(FlickDirection.None, stick.Step(new Vector2(0.4f, 0f)));
        }

        [Test]
        public void DiagonalPushPicksTheStrongerAxis()
        {
            Assert.AreEqual(FlickDirection.Up, new FlickDetector().Step(new Vector2(0.4f, 0.8f)));
            Assert.AreEqual(FlickDirection.Right, new FlickDetector().Step(new Vector2(0.8f, 0.4f)));
            Assert.AreEqual(FlickDirection.Down, new FlickDetector().Step(new Vector2(0.2f, -0.9f)));
        }
    }
}
