using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace RelicStack.Tests
{
    /// Plays the real run with a virtual controller: the D-pad and stick change lane, A jumps,
    /// D-pad down slides, B uses the ability, and X uses the item. The profile is saved and restored like RunSmokeTests.
    public sealed class ControllerRunTests
    {
        private const float MaxWaitSeconds = 3f;
        private static readonly string ProfilePath = Path.Combine(Application.persistentDataPath, "profile.json");

        private byte[] _savedProfile;
        private Gamepad _pad;
        private uint _buttons;   // the virtual controller's buttons and D-pad bits, sent as full states
        private Vector2 _stick;

        [SetUp]
        public void AddVirtualController()
        {
            _savedProfile = File.Exists(ProfilePath) ? File.ReadAllBytes(ProfilePath) : null;
            _pad = InputSystem.AddDevice<Gamepad>();
            _buttons = 0;
            _stick = Vector2.zero;
        }

        [TearDown]
        public void RemoveVirtualControllerAndRun()
        {
            if (_pad != null) InputSystem.RemoveDevice(_pad);
            _pad = null;

            if (_savedProfile != null) File.WriteAllBytes(ProfilePath, _savedProfile);
            else if (File.Exists(ProfilePath)) File.Delete(ProfilePath);

            RunObjectCleanup.DestroyRunObjects();
        }

        [UnityTest]
        public IEnumerator ControllerSteersJumpsSlidesAndUsesAbilityAndItem()
        {
            new GameObject("Bootstrap").AddComponent<RunBootstrap>();
            yield return null;

            var manager = Object.FindAnyObjectByType<RunManager>();
            var runner = Object.FindAnyObjectByType<RunnerController>();
            Assert.IsNotNull(manager, "RunManager was not created");
            Assert.IsNotNull(runner, "RunnerController was not created");
            Assert.AreEqual(GameState.Running, manager.State);
            Assert.AreEqual(1, runner.Lane, "the runner should start in the middle lane");

            // D-pad: right then left
            yield return Press(GamepadButton.DpadRight);
            Assert.AreEqual(2, runner.Lane, "D-pad right should move to the right lane");
            yield return Press(GamepadButton.DpadLeft);
            Assert.AreEqual(1, runner.Lane, "D-pad left should move back to the middle lane");

            // Stick: one push moves one lane, holding it over does not repeat, and it re-arms on release
            yield return Hold(new Vector2(-0.9f, 0f), 1);
            Assert.AreEqual(0, runner.Lane, "stick left should move to the left lane");
            yield return Hold(Vector2.zero, 1);
            yield return Hold(new Vector2(0.9f, 0f), 6);
            Assert.AreEqual(1, runner.Lane, "holding the stick right should move only once");
            yield return Hold(Vector2.zero, 1);
            yield return Hold(new Vector2(0.9f, 0f), 1);
            Assert.AreEqual(2, runner.Lane, "a new stick push should move again");
            yield return Hold(Vector2.zero, 1);
            yield return Press(GamepadButton.DpadLeft);
            Assert.AreEqual(1, runner.Lane, "back in the middle for the jump and slide checks");

            // A: jump
            yield return Press(GamepadButton.South);
            Assert.IsTrue(runner.Airborne, "A should make the runner jump");
            Assert.AreEqual(GameState.Running, manager.State, "the run stopped during the jump (a hit?)");
            yield return WaitUntilOnGround(runner);

            // D-pad down: slide
            yield return Press(GamepadButton.DpadDown);
            Assert.IsTrue(runner.Sliding, "D-pad down should make the runner slide");
            Assert.AreEqual(GameState.Running, manager.State, "the run stopped during the slide (a hit?)");

            // B: ability starts its cooldown
            Assert.That(manager.Session.AbilityCooldown, Is.EqualTo(0f).Within(0.0001f), "no ability should be cooling down yet");
            yield return Press(GamepadButton.East);
            Assert.Greater(manager.Session.AbilityCooldown, 0f, "B should use the ability");

            // X: item. Nothing is held, so nothing should happen and the run goes on.
            yield return Press(GamepadButton.West);
            Assert.IsNull(manager.HeldItem, "no item is held, so X should do nothing");
            Assert.AreEqual(GameState.Running, manager.State, "the run should still be going");
        }

        /// Presses a button or D-pad direction for one frame, then lets it go.
        private IEnumerator Press(GamepadButton button)
        {
            _buttons |= 1u << (int)button;
            SendState();
            yield return null;
            _buttons &= ~(1u << (int)button);
            SendState();
            yield return null;
        }

        /// Sets the left stick and keeps it there for the given number of frames.
        private IEnumerator Hold(Vector2 stick, int frames)
        {
            _stick = stick;
            SendState();
            for (int i = 0; i < frames; i++) yield return null;
        }

        private void SendState()
        {
            InputSystem.QueueStateEvent(_pad, new GamepadState { buttons = _buttons, leftStick = _stick });
        }

        /// Waits in game time rather than frames, because the editor's frames can be very short.
        private static IEnumerator WaitUntilOnGround(RunnerController runner)
        {
            float waited = 0f;
            while (runner.Airborne && waited < MaxWaitSeconds)
            {
                yield return new WaitForSeconds(0.02f);
                waited += 0.02f;
            }
            Assert.IsFalse(runner.Airborne, "the jump never came back down");
        }
    }
}
