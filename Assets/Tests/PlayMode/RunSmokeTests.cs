using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RelicStack.Tests
{
    /// Plays the real run scene. Any unexpected error in Unity's log fails the test.
    /// The test profile is saved to the same place as the game's profile, so it is restored after each test.
    public sealed class RunSmokeTests
    {
        private const float MaxRunSeconds = 120f;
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
        public IEnumerator RunStartsAndAdvancesWithoutErrors()
        {
            new GameObject("Bootstrap").AddComponent<RunBootstrap>();
            yield return null; // RunManager.Start runs on the first frame

            var manager = Object.FindAnyObjectByType<RunManager>();
            Assert.IsNotNull(manager, "RunManager was not created");
            Assert.IsNotNull(manager.Session, "run did not start");
            Assert.AreEqual(GameState.Running, manager.State);

            float startDistance = manager.Session.Distance;
            yield return new WaitForSeconds(0.5f);
            Assert.Greater(manager.Session.Distance, startDistance, "runner did not move forward");

            var runner = Object.FindAnyObjectByType<RunnerController>();
            runner.MoveLane(1);
            runner.MoveLane(-1);
            runner.TryJump(manager.Session.JumpMultiplier);
            runner.TrySlide();
            yield return new WaitForSeconds(0.5f);

            manager.UseAbility();
            manager.UseItem();
            yield return null;

            Assert.IsNotNull(Object.FindAnyObjectByType<RunHud>(), "HUD was not created");
        }

        /// Loads the real Run scene (with its own bootstrap and camera) and renders the main camera to a PNG.
        [UnityTest]
        public IEnumerator RunSceneRendersAndCapturesScreenshot()
        {
            SceneManager.LoadScene("Run");
            yield return null;
            yield return new WaitForSeconds(3f);

            Camera cam = Camera.main;
            Assert.IsNotNull(cam, "the Run scene has no main camera");

            // Overlay UI is only drawn to the screen, so draw the HUD through the camera for this capture.
            GameObject hudCanvas = GameObject.Find("HUD Canvas");
            Assert.IsNotNull(hudCanvas, "HUD canvas was not created");
            Canvas canvas = hudCanvas.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;

            const int width = 720;
            const int height = 1280;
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

            // Unity clears the project's Temp folder when a batch run exits, so save somewhere that stays.
            string home = System.Environment.GetFolderPath(System.Environment.SpecialFolder.UserProfile);
            string path = Path.Combine(home, "Library", "Logs", "relic-stack", "run-screenshot.png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, shot.EncodeToPNG());
            Object.Destroy(shot);
            Object.Destroy(target);

            Assert.IsTrue(File.Exists(path), "screenshot was not written");
        }

        [UnityTest]
        public IEnumerator FullRunEndsAndShowsResults()
        {
            new GameObject("Bootstrap").AddComponent<RunBootstrap>();
            yield return null;

            var manager = Object.FindAnyObjectByType<RunManager>();
            Assert.IsNotNull(manager, "RunManager was not created");

            // Stand still in the centre lane and never jump or slide, so hazards and the guardian catch up.
            // An obstacle hit ends the run at once. A guardian catch may still offer a revive, which the test accepts once.
            bool revived = false;
            float deadline = Time.realtimeSinceStartup + MaxRunSeconds;
            while (manager.State != GameState.Over && Time.realtimeSinceStartup < deadline)
            {
                if (manager.State == GameState.ReviveOffer)
                {
                    if (!revived)
                    {
                        manager.AcceptRevive();
                        revived = true;
                    }
                    else
                    {
                        manager.DeclineRevive();
                    }
                }
                yield return null;
            }

            Assert.AreEqual(GameState.Over, manager.State, "the run never ended");
                        Assert.IsNotNull(manager.LastResult, "run ended without a result");
            Assert.Greater(manager.LastResult.Hits, 0, "run ended without any hits");
            Assert.Greater(manager.Profile.Runs, 0, "run was not saved to the profile");

            yield return null; // HUD refreshes the results panel
            Assert.IsTrue(ResultsScreenIsVisible(), "results screen did not appear");

            manager.StartRun();
            yield return null;
            Assert.AreEqual(GameState.Running, manager.State, "play again did not start a new run");
        }

        private static bool ResultsScreenIsVisible()
        {
            foreach (Text t in Object.FindObjectsByType<Text>(FindObjectsInactive.Include))
            {
                if (t.isActiveAndEnabled && t.text.Contains("RUN OVER")) return true;
            }
            return false;
        }
    }
}
