using UnityEngine;

namespace RelicStack.Tests
{
    /// Removes every run object after a test, by component type, so a leftover manager cannot keep running into
    /// the next test. (Finding by name only removed the first match, and a second manager then kept running.)
    internal static class RunObjectCleanup
    {
        private static readonly string[] NamedObjects = { "Main Camera", "Guardian", "HUD Canvas", "EventSystem" };

        public static void DestroyRunObjects()
        {
            DestroyAll<RunManager>();
            DestroyAll<RunnerController>();
            DestroyAll<TrackGenerator>();
            DestroyAll<SceneryGenerator>();
            DestroyAll<RunHud>();
            DestroyAll<RunBootstrap>();

            foreach (string name in NamedObjects)
            {
                for (int i = 0; i < 10; i++)
                {
                    GameObject go = GameObject.Find(name);
                    if (go == null) break;
                    Object.DestroyImmediate(go);
                }
            }
        }

        private static void DestroyAll<T>() where T : Component
        {
            foreach (T component in Object.FindObjectsByType<T>(FindObjectsInactive.Include))
            {
                if (component != null) Object.DestroyImmediate(component.gameObject);
            }
        }
    }
}
