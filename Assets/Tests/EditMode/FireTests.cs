using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RelicStack.Tests
{
    /// The fire is soft, moving flame: a flame-shaped texture, additive blending, glowing coals, and a height that
    /// never passes the jump line once the particles are simulated.
    public sealed class FireTests
    {
        [Test]
        public void FlameTextureIsATongueNotASquare()
        {
            string disk = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "Assets/Environment/Textures/FlameSoft.png");
            Assert.IsTrue(System.IO.File.Exists(disk), "the flame texture should be built");

            var tex = new Texture2D(2, 2);
            Assert.IsTrue(tex.LoadImage(System.IO.File.ReadAllBytes(disk)));
            Color[] p = tex.GetPixels();
            int w = tex.width;
            int h = tex.height;
            Object.DestroyImmediate(tex);

            Assert.Less(p[0].a, 0.05f, "the bottom-left corner should be transparent");
            Assert.Less(p[(h - 1) * w].a, 0.05f, "the top-left corner should be transparent");
            Assert.Greater(p[(h / 8) * w + w / 2].a, 0.5f, "the base of the centre should be solid");
            Assert.Less(p[(h - 2) * w + w / 2].a, 0.3f, "the tip should be thin");
        }

        [Test]
        public void FlameMaterialIsAdditiveAndDoesNotWriteDepth()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Environment/Materials/Flame.mat");
            Assert.IsNotNull(mat, "the Flame material should be built");
            Assert.IsNotNull(mat.GetTexture("_BaseMap"), "the flame material should use the flame texture");
            Assert.AreEqual(1f, mat.GetFloat("_Surface"), "flames should be transparent");
            Assert.AreEqual((float)UnityEngine.Rendering.BlendMode.One, mat.GetFloat("_DstBlend"), "flames should add light");
            Assert.AreEqual(0f, mat.GetFloat("_ZWrite"), "flames should not write depth");
        }

        [Test]
        public void CoalsSitOnTheTroughAndGlow()
        {
            GameObject prefab = Resources.Load<GameObject>("Environment/FireBar");
            Transform coals = prefab.transform.Find("Coals");
            Assert.IsNotNull(coals, "FireBar has no Coals child");
            Color emission = coals.GetComponent<MeshRenderer>().sharedMaterial.GetColor("_EmissionColor");
            Assert.Greater(emission.maxColorComponent, 1f, "coals should glow");
            Assert.GreaterOrEqual(coals.localPosition.y, EnvironmentRules.FireTroughHeight - 0.02f, "coals should sit on the trough");
        }

        [Test]
        public void FireNeverClimbsPastTheJumpLineOnceSimulated()
        {
            GameObject fire = Object.Instantiate(Resources.Load<GameObject>("Environment/FireBar"));
            try
            {
                ParticleSystem[] systems = fire.GetComponentsInChildren<ParticleSystem>();
                Assert.Greater(systems.Length, 1, "FireBar should have flames and embers");
                foreach (ParticleSystem ps in systems)
                {
                    ps.Simulate(1.5f, true, true, true);
                    var parts = new ParticleSystem.Particle[ps.main.maxParticles];
                    int count = ps.GetParticles(parts);
                    Assert.Greater(count, 0, ps.name + " should have live particles");

                    float highest = float.MinValue;
                    for (int i = 0; i < count; i++) highest = Mathf.Max(highest, parts[i].position.y);
                    float top = ps.transform.localPosition.y + highest;
                    Assert.LessOrEqual(top, EnvironmentRules.LowBarTop + 0.02f, ps.name + " must stay under the jump line");
                }
            }
            finally
            {
                Object.DestroyImmediate(fire);
            }
        }
    }
}
