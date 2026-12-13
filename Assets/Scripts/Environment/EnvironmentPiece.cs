using UnityEngine;

namespace RelicStack
{
    /// Marks each visual the environment spawns. Fallback means its prefab was missing, so a grey box stands in.
    public sealed class EnvironmentPiece : MonoBehaviour
    {
        public string PrefabName;
        public bool Fallback;
    }
}
