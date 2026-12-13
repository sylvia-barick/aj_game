using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RelicStack.Tests
{
    /// Checks that the Aj runner switches between run, jump, slide and hit animations, that his legs and arms
    /// swing while running, and saves a close-up picture of each pose for a visual check.
    /// Pictures go to ~/Library/Logs/relic-stack/poses. The test profile is restored after each test.
    public sealed class CharacterAnimationTests
    {
        private const float StateTimeout = 3f;
        private static readonly string ProfilePath = Path.Combine(Application.persistentDataPath, "profile.json");
        private byte[] _savedProfile;

        [SetUp]
        public void SaveProfile()
        {
            _savedProfile = File.Exists(ProfilePath) ? File.ReadAllBytes(ProfilePath) : null;
        }

        [TearDown]
        public void RestoreProfileAndRemoveRunObjects()
        {
            if (_savedProfile != null) File.WriteAllBytes(ProfilePath, _savedProfile);
            else if (File.Exists(ProfilePath)) File.Delete(ProfilePath);

            RunObjectCleanup.DestroyRunObjects();
        }

        [UnityTest]
        public IEnumerator AnimatorSwitchesBetweenRunJumpSlideAndHit()
        {
            yield return LoadRunScene();

            var runner = Object.FindAnyObjectByType<RunnerController>();
            Assert.IsNotNull(runner, "runner was not created");
            Animator animator = runner.GetComponent<Animator>();
            Assert.IsNotNull(animator, "runner has no Animator");
            Assert.IsNotNull(animator.runtimeAnimatorController, "runner's Animator has no controller");

            yield return WaitFor(() => In(animator, "Run"));
            Assert.IsTrue(In(animator, "Run"), "runner did not start in the Run animation");

            runner.TryJump(1f);
            yield return WaitFor(() => In(animator, "Jump"));
            Assert.IsTrue(In(animator, "Jump"), "jump did not play the Jump animation");

            yield return WaitFor(() => !runner.Airborne);
            yield return WaitFor(() => In(animator, "Run"));
            Assert.IsTrue(In(animator, "Run"), "runner did not return to Run after landing");

            runner.TrySlide();
            yield return WaitFor(() => In(animator, "Slide"));
            Assert.IsTrue(In(animator, "Slide"), "slide did not play the Slide animation");

            yield return WaitFor(() => In(animator, "Run"));
            Assert.IsTrue(In(animator, "Run"), "runner did not get up after sliding");

            runner.PlayHit();
            yield return WaitFor(() => In(animator, "Hit"));
            Assert.IsTrue(In(animator, "Hit"), "hit did not play the Hit animation");
        }

        [UnityTest]
        public IEnumerator LegsAndArmsSwingWhileRunning()
        {
            yield return LoadRunScene();

            var runner = Object.FindAnyObjectByType<RunnerController>();
            Assert.IsNotNull(runner, "runner was not created");
            Animator animator = runner.GetComponent<Animator>();
            Transform leg = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            Transform arm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            Assert.IsNotNull(leg, "left leg bone is missing from the Aj avatar");
            Assert.IsNotNull(arm, "left arm bone is missing from the Aj avatar");

            // Measure how far each limb turns from where it starts. One second covers more than a full stride.
            Quaternion legStart = leg.localRotation;
            Quaternion armStart = arm.localRotation;
            float legMax = 0f;
            float armMax = 0f;
            float end = Time.realtimeSinceStartup + 1f;
            while (Time.realtimeSinceStartup < end)
            {
                legMax = Mathf.Max(legMax, Quaternion.Angle(legStart, leg.localRotation));
                armMax = Mathf.Max(armMax, Quaternion.Angle(armStart, arm.localRotation));
                yield return null;
            }

            Assert.Greater(legMax, 15f, "legs do not swing while running");
            Assert.Greater(armMax, 15f, "arms do not swing while running");
        }

        /// Saves a close-up of the run, walk, jump, slide, hit and wave poses. Each pose is set directly on the
        /// Animator and captured in the same frame, so the pictures don't depend on obstacles or timing.
        /// Look at the pictures in ~/Library/Logs/relic-stack/poses to check them by eye.
        [UnityTest]
        public IEnumerator SavesCloseUpPictureOfEachPose()
        {
            yield return LoadRunScene();

            var runner = Object.FindAnyObjectByType<RunnerController>();
            Assert.IsNotNull(runner, "runner was not created");
            Animator animator = runner.GetComponent<Animator>();
            Camera cam = Camera.main;
            Assert.IsNotNull(cam, "the Run scene has no main camera");

            // Follow the character from close up. The chase camera and the HUD would get in the way of these pictures.
            var chase = cam.GetComponent<ChaseCamera>();
            if (chase != null) chase.enabled = false;
            GameObject hud = GameObject.Find("HUD Canvas");
            if (hud != null) hud.SetActive(false);

            PosePicture(animator, runner, cam, "Run", 0.25f, airborne: false, sliding: false, "1-run");
            yield return null;
            PosePicture(animator, runner, cam, "Walk", 0.3f, airborne: false, sliding: false, "2-walk");
            yield return null;
            PosePicture(animator, runner, cam, "Jump", 0.35f, airborne: true, sliding: false, "3-jump");
            yield return null;
            PosePicture(animator, runner, cam, "Slide", 0.5f, airborne: false, sliding: true, "4-slide");
            yield return null;
            PosePicture(animator, runner, cam, "Hit", 0.2f, airborne: false, sliding: false, "5-hit");
            yield return null;
            PosePicture(animator, runner, cam, "Wave", 0.4f, airborne: false, sliding: false, "6-wave");
        }

        private static IEnumerator LoadRunScene()
        {
            SceneManager.LoadScene("Run");
            yield return null;
            yield return new WaitForSeconds(0.3f);
        }

        /// True when the Animator is in the state now, or is blending into it.
        private static bool In(Animator animator, string state)
        {
            if (animator.GetCurrentAnimatorStateInfo(0).IsName(state)) return true;
            return animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).IsName(state);
        }

        /// Waits frame by frame until the condition is true, or gives up after StateTimeout seconds.
        private static IEnumerator WaitFor(System.Func<bool> condition)
        {
            float end = Time.realtimeSinceStartup + StateTimeout;
            while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        }

        /// Sets the animator to one state at a given point in its clip, then takes the picture in the same frame.
        /// The flags are set first so the Animator doesn't leave the state (for example Jump, once landed).
        private static void PosePicture(Animator animator, RunnerController runner, Camera cam, string state,
                                        float normalizedTime, bool airborne, bool sliding, string name)
        {
            animator.SetBool("Airborne", airborne);
            animator.SetBool("Sliding", sliding);
            animator.Play(state, 0, normalizedTime);
            animator.Update(0f);
            FrameCharacter(runner, cam);
            Capture(cam, name);
        }

        private static void FrameCharacter(RunnerController runner, Camera cam)
        {
            Vector3 focus = runner.transform.position + Vector3.up;
            cam.transform.position = focus + new Vector3(1.4f, 0.5f, -3.4f);
            cam.transform.LookAt(focus);
        }

        private static void Capture(Camera cam, string name)
        {
            const int width = 540;
            const int height = 960;
            var target = new RenderTexture(width, height, 24);
            cam.targetTexture = target;
            cam.Render();
            cam.targetTexture = null;

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            shot.Apply();
            RenderTexture.active = previous;

            string home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
            string dir = Path.Combine(home, "Library", "Logs", "relic-stack", "poses");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name + ".png");
            File.WriteAllBytes(path, shot.EncodeToPNG());
            Object.Destroy(shot);
            Object.Destroy(target);

            Assert.IsTrue(File.Exists(path), "pose picture was not written: " + path);
        }
        [UnityTest]
        public IEnumerator SlidingDropsAjUnderTheArch()
        {
            SceneManager.LoadScene("Run");
            yield return null;
            RunnerController runner = Object.FindAnyObjectByType<RunnerController>();
            Assert.IsNotNull(runner, "no runner in the Run scene");

            yield return new WaitForSeconds(0.2f);
            float standingTop = TopOfAj(runner);

            Assert.IsTrue(runner.TrySlide(), "the runner refused to slide on the ground");
            yield return new WaitForSeconds(0.4f);
            float slidingTop = TopOfAj(runner);

            Assert.Greater(standingTop, RelicStack.EnvironmentRules.HighBarBottom,
                           "standing Aj should be tall enough to hit the arch (top " + standingTop + " m)");
            Assert.Less(slidingTop, RelicStack.EnvironmentRules.HighBarBottom,
                        "sliding Aj's top must pass under the arch (top " + slidingTop + " m)");
        }

        private static float TopOfAj(RunnerController runner)
        {
            float top = float.MinValue;
            foreach (SkinnedMeshRenderer r in runner.GetComponentsInChildren<SkinnedMeshRenderer>())
                top = Mathf.Max(top, r.bounds.max.y);
            return top;
        }
    }
}
