using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RelicStack.Tests
{
    /// Runs the real Run scene and checks that the temple scenery is built from the prefabs (no grey stand-ins).
    /// Saves a picture of the run to ~/Library/Logs/relic-stack/environment-run.png for a visual check.
    public sealed class EnvironmentRunTests
    {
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
        public IEnumerator RunIsBuiltFromTheTemplePrefabs()
        {
            SceneManager.LoadScene("Run");
            yield return null;
            yield return new WaitForSeconds(3f); // a few seconds of running puts obstacles on screen

            EnvironmentPiece[] pieces = Object.FindObjectsByType<EnvironmentPiece>(FindObjectsInactive.Include);
            var names = new HashSet<string>();
            var standIns = new List<string>();
            foreach (EnvironmentPiece piece in pieces)
            {
                names.Add(piece.PrefabName);
                if (piece.Fallback) standIns.Add(piece.PrefabName);
            }

            Assert.IsEmpty(standIns, "grey stand-ins were used for: " + string.Join(", ", standIns));
            Assert.IsTrue(names.Contains("Ground"), "no ground was built");
            Assert.IsTrue(names.Contains("PathSlab"), "no path was built");
            Assert.IsTrue(names.Contains("SideWall"), "no temple walls were built");
            Assert.IsTrue(names.Contains("Pillar"), "no pillars were built");
            Assert.IsTrue(names.Contains("Rock") || names.Contains("FireBar") || names.Contains("HangingBeam"),
                          "no obstacle visuals were built");

            Camera cam = Camera.main;
            Assert.IsNotNull(cam, "the Run scene has no main camera");
            Capture(cam, "environment-run");
        }

        [UnityTest]
        public IEnumerator RunCameraIsDrawnLastSoNoOtherCameraCoversTheWorld()
        {
            SceneManager.LoadScene("Run");
            yield return null;
            yield return new WaitForSeconds(2f); // give any other scene camera time to appear

            Camera run = Camera.main;
            Assert.IsNotNull(run, "the Run scene has no main camera");
            foreach (Camera other in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (other == run || !other.enabled) continue;
                Assert.Less(other.depth, run.depth,
                            "camera '" + other.name + "' is drawn after the run camera and covers the world");
            }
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
            string dir = Path.Combine(home, "Library", "Logs", "relic-stack");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name + ".png");
            File.WriteAllBytes(path, shot.EncodeToPNG());
            Object.Destroy(shot);
            Object.Destroy(target);

            Assert.IsTrue(File.Exists(path), "picture was not written: " + path);
        }
    }
}
