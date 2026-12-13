using NUnit.Framework;
using UnityEngine;

namespace RelicStack.Tests
{
    /// Collectibles use URP materials. The built-in primitives draw pink in URP.
    public sealed class CollectibleVisualTests
    {
        [Test]
        public void CoinIsAGoldUrpMaterial()
        {
            GameObject coin = CollectibleFactory.Coin(Elements.Coin(RelicType.Idol), null, Vector3.zero);
            try
            {
                Material m = coin.GetComponent<Renderer>().sharedMaterial;
                Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name);
                Color c = m.GetColor("_BaseColor");
                Assert.Greater(c.r, 0.9f, "gold should be bright red");
                Assert.Less(c.b, 0.4f, "gold should have little blue");
            }
            finally
            {
                Object.DestroyImmediate(coin);
            }
        }

        [Test]
        public void ElementBlockIsAPlainUrpCubeInItsElementColour()
        {
            Element iron = Elements.Cube(PowerUpType.Magnet);
            GameObject block = CollectibleFactory.ElementBlock(iron, null, Vector3.zero);
            try
            {
                Material m = block.GetComponent<Renderer>().sharedMaterial;
                Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name);
                Color c = m.GetColor("_BaseColor");
                Assert.AreEqual(iron.R, c.r, 0.001f);
                Assert.AreEqual(iron.G, c.g, 0.001f);
                Assert.AreEqual(iron.B, c.b, 0.001f);
                Assert.AreEqual(0, block.GetComponentsInChildren<TextMesh>().Length, "element cubes carry no symbols");
            }
            finally
            {
                Object.DestroyImmediate(block);
            }
        }
    }
}
