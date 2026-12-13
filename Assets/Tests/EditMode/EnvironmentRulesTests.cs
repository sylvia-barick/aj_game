using NUnit.Framework;
using UnityEngine;

namespace RelicStack.Tests
{
    /// Checks the built environment prefabs against the gameplay rules in EnvironmentRules. If a fire jet rises above
    /// the jump line it asks for, or the arch sits at the wrong height, these tests fail.
    public sealed class EnvironmentRulesTests
    {
        private const float Tolerance = 0.01f;

        private static readonly string[] AllPieces =
        {
            "Rock", "RockPile", "FireBar", "HangingBeam", "PathSlab", "SideWall", "Pillar", "Torch", "JungleTree", "Ground",
        };

        private static GameObject Prefab(string name)
        {
            GameObject go = Resources.Load<GameObject>("Environment/" + name);
            Assert.IsNotNull(go, "Environment/" + name + " is missing. Run Relic Stack > Build Environment.");
            return go;
        }

        [Test]
        public void EveryEnvironmentPieceIsBuilt()
        {
            foreach (string name in AllPieces) Prefab(name);
        }

        [Test]
        public void LaneRockFillsOneLaneAndStandsOnTheGround()
        {
            Transform rock = Prefab("Rock").transform.Find("Boulder");
            Assert.IsNotNull(rock, "Rock has no Boulder child");
            Bounds bounds = rock.GetComponent<MeshFilter>().sharedMesh.bounds;

            Assert.AreEqual(EnvironmentRules.RockWidth, bounds.size.x, Tolerance, "rock width");
            Assert.AreEqual(EnvironmentRules.RockHeight, bounds.size.y, Tolerance, "rock height");
            Assert.AreEqual(EnvironmentRules.RockDepth, bounds.size.z, Tolerance, "rock depth");
            Assert.AreEqual(0f, bounds.min.y, Tolerance, "rock should stand on the ground");
        }

        [Test]
        public void FireJetsRiseExactlyToTheJumpLine()
        {
            GameObject fire = Prefab("FireBar");
            Transform trough = fire.transform.Find("Trough");
            ParticleSystem flames = fire.GetComponentInChildren<ParticleSystem>();
            Assert.IsNotNull(trough, "FireBar has no Trough child");
            Assert.IsNotNull(flames, "FireBar has no flames");

            float troughTop = trough.localPosition.y + trough.localScale.y * 0.5f;
            Assert.AreEqual(EnvironmentRules.FireTroughHeight, troughTop, Tolerance, "trough top");

            float rise = flames.velocityOverLifetime.y.constantMax * flames.main.startLifetime.constant;
            float flameTop = flames.transform.localPosition.y + rise;
            Assert.AreEqual(EnvironmentRules.LowBarTop, flameTop, Tolerance, "flames must top out at the jump line");
        }

        [Test]
        public void FireTroughSpansTheWholePath()
        {
            Transform trough = Prefab("FireBar").transform.Find("Trough");
            Assert.AreEqual(EnvironmentRules.BarWidth, trough.localScale.x, Tolerance);
        }

        [Test]
        public void HangingBeamSpansExactlyTheSlideWindow()
        {
            Transform lintel = Prefab("HangingBeam").transform.Find("Lintel");
            Assert.IsNotNull(lintel, "HangingBeam has no Lintel child");

            float bottom = lintel.localPosition.y - lintel.localScale.y * 0.5f;
            float top = lintel.localPosition.y + lintel.localScale.y * 0.5f;
            Assert.AreEqual(EnvironmentRules.HighBarBottom, bottom, Tolerance, "lintel bottom");
            Assert.AreEqual(EnvironmentRules.HighBarTop, top, Tolerance, "lintel top");
        }

        [Test]
        public void ArchPillarsStandOutsideTheLanes()
        {
            Transform pillar = Prefab("HangingBeam").transform.Find("PillarRight");
            Assert.IsNotNull(pillar, "HangingBeam has no PillarRight child");

            float innerEdge = Mathf.Abs(pillar.localPosition.x) - pillar.localScale.x * 0.5f;
            Assert.Greater(innerEdge, RunnerController.LaneWidth * 1.5f, "arch pillars must not stand in a lane");
        }

        [Test]
        public void PathSlabMatchesOneTrackRow()
        {
            Transform slab = Prefab("PathSlab").transform.Find("Slab");
            Assert.IsNotNull(slab, "PathSlab has no Slab child");
            Assert.AreEqual(EnvironmentRules.PathWidth, slab.localScale.x, Tolerance, "path width");
            Assert.AreEqual(EnvironmentRules.RowSpacing, slab.localScale.z, Tolerance, "row depth");
        }

        [Test]
        public void WallsAndPillarsSitBesideThePath()
        {
            float pathEdge = EnvironmentRules.PathWidth * 0.5f;
            Assert.Greater(EnvironmentRules.WallX - 0.3f, pathEdge, "walls must start outside the path");
            Assert.Greater(EnvironmentRules.PillarX - 0.6f, EnvironmentRules.WallX + 0.3f, "pillars must stand behind the walls");
        }
    }
}
