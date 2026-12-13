using UnityEngine;

namespace RelicStack
{
    /// Smooth chase camera behind and above the runner.
    public sealed class ChaseCamera : MonoBehaviour
    {
        private static readonly Vector3 Offset = new Vector3(0f, 4.5f, -9f);
        private Transform _target;

        private void LateUpdate()
        {
            if (_target == null)
            {
                RunnerController runner = FindAnyObjectByType<RunnerController>();
                if (runner == null) return;
                _target = runner.transform;
            }

            Vector3 desired = _target.position + Offset;
            float t = 1f - Mathf.Exp(-8f * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, t);
            transform.LookAt(_target.position + new Vector3(0f, 1.2f, 6f));
        }
    }
}
