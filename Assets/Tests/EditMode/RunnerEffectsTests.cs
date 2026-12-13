using NUnit.Framework;
using UnityEngine;

namespace RelicStack.Tests
{
    /// Aj has no square particle puffs (the dust and sparkle boxes around him were removed).
    [TestFixture]
    public class RunnerEffectsTests
    {
        [Test]
        public void RunnerPrefabHasNoParticleBoxes()
        {
            GameObject prefab = Resources.Load<GameObject>("Characters/Runner");
            Assert.IsNotNull(prefab, "The runner prefab is missing from Resources/Characters.");
            Assert.AreEqual(0, prefab.GetComponentsInChildren<ParticleSystem>(true).Length);
        }
    }
}
