using NUnit.Framework;
using UnityEngine;

namespace RelicStack.Tests
{
    /// Grass is real 3D blades beside and on the path, roses are red, and the ground, path and edges share one green.
    public sealed class GrassTests
    {
        [Test]
        public void GrassVariantsRepeatOnlyEveryFourRows()
        {
            Assert.AreEqual("PathSlab", EnvironmentRules.VariantName("PathSlab", 0));
            Assert.AreEqual("PathSlab1", EnvironmentRules.VariantName("PathSlab", 5));
            Assert.AreEqual("SideGrass", EnvironmentRules.VariantName("SideGrass", 8));
        }

        [Test]
        public void SideGrassIsThreeDBladesWithRedRoses()
        {
            GameObject prefab = Resources.Load<GameObject>("Environment/SideGrass");
            Assert.IsNotNull(prefab, "the SideGrass prefab should be built");
            Transform child = prefab.transform.Find("SideGrass");
            Mesh mesh = child.GetComponent<MeshFilter>().sharedMesh;

            Assert.AreEqual(2, mesh.subMeshCount, "blades and roses should be separate submeshes");
            Assert.Greater(mesh.GetTriangles(0).Length / 3, 500, "there should be many blades");
            Assert.Greater(mesh.GetTriangles(1).Length / 3, 0, "there should be roses");

            Color rose = child.GetComponent<MeshRenderer>().sharedMaterials[1].GetColor("_BaseColor");
            Assert.Greater(rose.r, 0.5f);
            Assert.Less(rose.g, 0.2f);
            Assert.Less(rose.b, 0.2f);

            Bounds b = mesh.bounds;
            Assert.LessOrEqual(Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)), 22.5f, "grass stays near the path, within 22 m plus blade spread");
            // blades may lean a little past their row edge, which is fine for scenery
            Assert.GreaterOrEqual(b.min.z, -0.2f);
            Assert.LessOrEqual(b.max.z, EnvironmentRules.RowSpacing + 0.2f);
            Assert.Less(b.max.y, 1f, "grass stays low");
        }

        [Test]
        public void PathGrassStaysOnThePathAndHasNoRoses()
        {
            GameObject prefab = Resources.Load<GameObject>("Environment/PathSlab");
            Assert.IsNotNull(prefab, "the PathSlab prefab should be built");
            Mesh mesh = prefab.transform.Find("PathGrass").GetComponent<MeshFilter>().sharedMesh;

            Assert.AreEqual(1, mesh.subMeshCount, "the path has blades only");
            Bounds b = mesh.bounds;
            Assert.LessOrEqual(Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x)), EnvironmentRules.PathWidth * 0.5f);
        }

        [Test]
        public void GroundPathAndEdgesShareOneGreen()
        {
            Color ground = BaseColour(Resources.Load<GameObject>("Environment/Ground"), "Moss");
            GameObject path = Resources.Load<GameObject>("Environment/PathSlab");
            Assert.AreEqual(ground, BaseColour(path, "Slab"));
            Assert.AreEqual(ground, BaseColour(path, "EdgeLeft"));
            Assert.AreEqual(ground, BaseColour(path, "EdgeRight"));
        }

        private static Color BaseColour(GameObject prefab, string child)
        {
            return prefab.transform.Find(child).GetComponent<MeshRenderer>().sharedMaterial.GetColor("_BaseColor");
        }
    }
}
