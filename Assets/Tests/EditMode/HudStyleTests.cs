using NUnit.Framework;
using UnityEngine;

namespace RelicStack.Tests
{
    /// The HUD is set in a bundled font. If it is missing, the HUD quietly falls back to the old default font.
    public sealed class HudStyleTests
    {
        [Test]
        public void HudFontIsBundled()
        {
            Assert.IsNotNull(Resources.Load<Font>("Fonts/Inter-Regular"));
        }
    }
}
