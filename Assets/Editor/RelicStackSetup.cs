using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RelicStack.Tools
{
    /// Editor helper: creates Assets/Scenes/Run.unity with a RunBootstrap object and adds it to Build Settings.
    /// Run it from the menu "Relic Stack > Create Run Scene", or from the command line with -executeMethod.
    public static class RelicStackSetup
    {
        private const string ScenePath = "Assets/Scenes/Run.unity";

        [MenuItem("Relic Stack/Create Run Scene")]
        public static void CreateRunScene()
        {
            Directory.CreateDirectory("Assets/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            new GameObject("RunBootstrap").AddComponent<RunBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.Refresh();

            Debug.Log("Relic Stack: created " + ScenePath);
        }
    }
}
