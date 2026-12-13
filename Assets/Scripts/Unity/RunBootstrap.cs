using UnityEngine;

namespace RelicStack
{
    /// Put this on one empty GameObject in the Run scene. It creates the runner, track, scenery, HUD and camera at
    /// runtime, so the scene stays tiny and the prototype is easy to change from code.
    public sealed class RunBootstrap : MonoBehaviour
    {
        private const string RunnerPrefab = "Characters/Runner";
        private static readonly Color JungleHaze = new Color(0.55f, 0.72f, 0.66f);

        private void Awake()
        {
            // The runner comes from a prefab in Resources. Build it with Relic Stack > Build Mixamo Runner.
            GameObject prefab = Resources.Load<GameObject>(RunnerPrefab);
            if (prefab == null)
            {
                Debug.LogError("Relic Stack: missing Resources/Characters/Runner prefab. Run Relic Stack > Build Mixamo Runner.");
                return;
            }

            // Order matters: RunManager looks up the others when it wakes up.
            GameObject runner = Instantiate(prefab);
            runner.name = "Runner";
            new GameObject("Track").AddComponent<TrackGenerator>();
            new GameObject("Scenery").AddComponent<SceneryGenerator>();
            new GameObject("HUD").AddComponent<RunHud>();
            new GameObject("RunManager").AddComponent<RunManager>();

            // Jungle haze: distant trees and rocks fade into the sky colour.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = JungleHaze;
            RenderSettings.fogStartDistance = 35f;
            RenderSettings.fogEndDistance = 110f;

            Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = JungleHaze;
                // Draw this camera last. Another camera in the scene clears to a Skybox and would otherwise
                // paint over the whole world, so the run camera's solid haze clear has to come after it.
                cam.depth = 100f;
                cam.gameObject.AddComponent<ChaseCamera>();
            }
        }
    }
}
