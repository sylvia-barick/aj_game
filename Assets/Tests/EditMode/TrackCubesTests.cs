using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace RelicStack.Tests
{
    /// The element cubes (power-up pickups) are no longer put on the track.
    [TestFixture]
    public class TrackCubesTests
    {
        [Test]
        public void GeneratedTrackHasNoElementCubes()
        {
            for (uint seed = 1; seed <= 5; seed++)
            {
                var host = new GameObject("TrackUnderTest");
                try
                {
                    TrackGenerator track = host.AddComponent<TrackGenerator>();
                    track.Reset(seed);
                    track.Tick(0f); // generates rows up to 90 m ahead

                    Transform[] pieces = host.GetComponentsInChildren<Transform>();
                    Assert.Greater(pieces.Length, 10, "the track should have generated pieces (seed " + seed + ")");

                    int cubes = pieces.Count(t => t.name.StartsWith("Element "));
                    Assert.AreEqual(0, cubes, "element cubes on the track (seed " + seed + ")");
                }
                finally
                {
                    Object.DestroyImmediate(host);
                }
            }
        }
    }
}
