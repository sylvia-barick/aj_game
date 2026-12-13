using UnityEngine;

namespace RelicStack
{
    public enum FlickDirection { None, Left, Right, Up, Down }

    /// Touch and controller rules, kept free of Unity input calls so the tests can check them without a device.
    public static class InputRules
    {
        /// Movement in pixels that counts as a swipe. Less than this is a tap or nothing.
        public const float SwipeDistance = 60f;

        /// A finger or click that ends within this many seconds, and barely moved, is a tap.
        public const float TapMaxSeconds = 0.3f;

        public static bool IsTap(Vector2 movement, float seconds)
        {
            return movement.magnitude <= SwipeDistance && seconds <= TapMaxSeconds;
        }
    }

    /// Turns a stick push into one action. The stick must return near the centre before it can fire again,
    /// so holding it over does not repeat the move.
    public sealed class FlickDetector
    {
        private const float PushAmount = 0.6f;  // how far the stick must go to count as a push
        private const float RestAmount = 0.3f;  // how close to the centre it must come back before the next push

        private bool _armed = true;

        public FlickDirection Step(Vector2 stick)
        {
            float amount = stick.magnitude;
            if (amount < RestAmount)
            {
                _armed = true;
                return FlickDirection.None;
            }
            if (!_armed || amount < PushAmount) return FlickDirection.None;

            _armed = false;
            if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y)) return stick.x > 0f ? FlickDirection.Right : FlickDirection.Left;
            return stick.y > 0f ? FlickDirection.Up : FlickDirection.Down;
        }
    }
}
