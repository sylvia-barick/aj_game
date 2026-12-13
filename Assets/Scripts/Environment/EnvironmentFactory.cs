using System.Collections.Generic;
using UnityEngine;

namespace RelicStack
{
    /// Spawns environment pieces from Resources/Environment (built by Relic Stack > Build Environment).
    /// If a prefab is missing the game still runs: a grey box stands in, marked as a fallback.
    public static class EnvironmentFactory
    {
        private const string Folder = "Environment/";
        private static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();

        public static GameObject Spawn(string name, Transform parent, Vector3 localPosition,
                                       float yawDegrees = 0f, float uniformScale = 1f)
        {
            GameObject prefab = Load(name);
            GameObject go;
            if (prefab != null)
            {
                go = Object.Instantiate(prefab, parent);
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(go.GetComponent<Collider>());
                go.name = name;
                go.transform.SetParent(parent, false);
                go.GetComponent<Renderer>().material.color = new Color(0.5f, 0.5f, 0.5f);
            }

            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(0f, yawDegrees, 0f);
            go.transform.localScale = Vector3.one * uniformScale;

            EnvironmentPiece piece = go.AddComponent<EnvironmentPiece>();
            piece.PrefabName = name;
            piece.Fallback = prefab == null;
            return go;
        }

        private static GameObject Load(string name)
        {
            if (Cache.TryGetValue(name, out GameObject cached)) return cached;
            GameObject prefab = Resources.Load<GameObject>(Folder + name);
            Cache[name] = prefab;
            return prefab;
        }
    }
}
