using System;
using NUnit.Framework;

namespace RelicStack.Tests
{
    /// Coins are made of the metal real coins use. Power-up cubes are real elements with a reason.
    public sealed class ElementsTests
    {
        [Test]
        public void CoinsAreRealCoinMetals()
        {
            Assert.AreEqual("Au", Elements.Coin(RelicType.Idol).Symbol);
            Assert.AreEqual("Ag", Elements.Coin(RelicType.SunDisk).Symbol);
            Assert.AreEqual("Pt", Elements.Coin(RelicType.Crystal).Symbol);
        }

        [Test]
        public void EveryPowerUpIsAnElementWithAName()
        {
            foreach (PowerUpType type in Enum.GetValues(typeof(PowerUpType)))
            {
                Assert.IsFalse(string.IsNullOrEmpty(Elements.Cube(type).Symbol), type + " has no symbol");
                Assert.IsFalse(string.IsNullOrEmpty(Elements.ItemName(type)), type + " has no name");
            }
        }

        [Test]
        public void NewPowerUpsHaveTheirElements()
        {
            Assert.AreEqual("He", Elements.Cube(PowerUpType.SuperShoes).Symbol);
            Assert.AreEqual("Helium Shoes", Elements.ItemName(PowerUpType.SuperShoes));
            Assert.AreEqual("N", Elements.Cube(PowerUpType.Freeze).Symbol);
            Assert.AreEqual("Gold Rush", Elements.ItemName(PowerUpType.GoldRush));
        }
    }
}
