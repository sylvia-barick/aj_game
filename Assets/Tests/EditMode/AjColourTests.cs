using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace RelicStack.Tests
{
    /// Aj should wear his original Mixamo colours. A material without a colour map renders white.
    public sealed class AjColourTests
    {
        [Test]
        public void EveryAjMaterialUsesTheColourMap()
        {
            GameObject runner = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Characters/Runner.prefab");
            Assert.IsNotNull(runner, "the runner prefab is missing");

            SkinnedMeshRenderer[] renderers = runner.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.Greater(renderers.Length, 0, "Aj has no skinned meshes");
            foreach (SkinnedMeshRenderer r in renderers)
            {
                foreach (Material m in r.sharedMaterials)
                {
                    Assert.IsNotNull(m, r.name + " has an empty material slot");
                    Assert.IsNotNull(m.GetTexture("_BaseMap"),
                        r.name + " material '" + m.name + "' has no colour map, so it renders white");
                }
            }
        }
    }
}
