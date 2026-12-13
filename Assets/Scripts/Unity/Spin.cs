using UnityEngine;

namespace RelicStack
{
    /// Turns a collectible slowly around the vertical axis, so a coin flips and an element symbol turns in view.
    public sealed class Spin : MonoBehaviour
    {
        private const float DegreesPerSecond = 120f;

        private void Update()
        {
            transform.Rotate(0f, DegreesPerSecond * Time.deltaTime, 0f, Space.World);
        }
    }
}
