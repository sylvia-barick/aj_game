using System.Collections.Generic;
using UnityEngine;

namespace RelicStack
{
    /// Builds the coins and element blocks on the track. The built-in primitives draw pink in URP, so every
    /// collectible gets a URP material in its element's colour.
    public static class CollectibleFactory
    {
        private const float BlockSize = 0.7f;

        private static readonly Dictionary<string, Material> ElementMaterials = new Dictionary<string, Material>();

        public static Material MakeMaterial(Color color, float metallic, float smoothness)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(lit);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        /// A coin of the given metal. It stands on edge and turns, so it reads as a coin.
        public static GameObject Coin(Element metal, Transform parent, Vector3 position)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            RemoveCollider(go);
            go.name = "Coin " + metal.Name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(0.7f, 0.05f, 0.7f);
            go.GetComponent<Renderer>().sharedMaterial = MaterialFor(metal);
            go.AddComponent<Spin>();
            return go;
        }

        /// A plain cube in its element's colour. It turns slowly so its faces catch the light.
        public static GameObject ElementBlock(Element element, Transform parent, Vector3 position)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            RemoveCollider(go);
            go.name = "Element " + element.Symbol;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * BlockSize;
            go.GetComponent<Renderer>().sharedMaterial = MaterialFor(element);

            go.AddComponent<Spin>();
            return go;
        }

        /// Collectibles only collect by distance, so they don't need colliders. Edit mode needs DestroyImmediate.
        private static void RemoveCollider(GameObject go)
        {
            Collider c = go.GetComponent<Collider>();
            if (c == null) return;
            if (Application.isPlaying) Object.Destroy(c);
            else Object.DestroyImmediate(c);
        }

        private static Material MaterialFor(Element element)
        {
            if (!ElementMaterials.TryGetValue(element.Symbol, out Material mat) || mat == null)
            {
                mat = MakeMaterial(new Color(element.R, element.G, element.B), element.Metallic, element.Smoothness);
                ElementMaterials[element.Symbol] = mat;
            }
            return mat;
        }
    }
}
