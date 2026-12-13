using System.Linq;
using RelicStack;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RelicStack.Tools
{
    /// Builds the runner from Mixamo's character (Aj) and its In Place animations in Assets/Models/Mixamo.
    /// It sets every FBX to a Humanoid rig, builds the Animator (Run, Jump, Slide, Walk, Wave and Hit), and saves
    /// Resources/Characters/Runner.prefab with the particle effects. Menu: Relic Stack > Build Mixamo Runner.
    /// Batch: -executeMethod RelicStack.Tools.MixamoRunnerBuilder.BuildMixamoRunner
    public static class MixamoRunnerBuilder
    {
        private const string ModelFolder = "Assets/Models/Mixamo/";
        private const string CharacterPath = ModelFolder + "Aj_TPose.fbx";
        private const string TextureFolder = ModelFolder + "Textures/";
        private const string MaterialFolder = ModelFolder + "Materials/";
        private const string ControllerPath = "Assets/Animation/RunnerController.controller";
        private const string PrefabPath = "Assets/Resources/Characters/Runner.prefab";

        [MenuItem("Relic Stack/Build Mixamo Runner")]
        public static void BuildMixamoRunner()
        {
            try
            {
                EnsureFolder("Assets/Animation");
                EnsureFolder("Assets/Materials");
                EnsureFolder("Assets/Resources/Characters");

                ConfigureCharacter();
                Avatar avatar = AssetDatabase.LoadAssetAtPath<Avatar>(CharacterPath);
                if (avatar == null) throw new System.Exception("No humanoid avatar was created for " + CharacterPath);

                // Run loops. Jump and crouch play once and hold their last pose.
                AnimationClip run = ConfigureMotion("Aj_Run", avatar, loop: true);
                AnimationClip jump = ConfigureMotion("Aj_Jump", avatar, loop: false);
                AnimationClip crouch = ConfigureMotion("Aj_Crouch", avatar, loop: false);
                AnimationClip walk = ConfigureMotion("Aj_Walk", avatar, loop: true);
                AnimationClip wave = ConfigureMotion("Aj_Wave", avatar, loop: false);

                AnimatorController controller = CreateController(run, jump, crouch, walk, wave);
                BuildPrefab(avatar, controller);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("Relic Stack: built Mixamo runner at " + PrefabPath);
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogError("Relic Stack: Mixamo runner build failed: " + e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        // ---------- Import settings ----------

        private static void ConfigureCharacter()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(CharacterPath);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            LinkColourMaps();
        }

        /// Mixamo's FBX keeps Aj's colour maps inside the file, but Unity doesn't link them, so he renders white.
        /// The diffuse map was pulled out of the FBX once and lives in Textures/. This makes one material per Mixamo
        /// material that uses it, and remaps the FBX's materials to those.
        private static void LinkColourMaps()
        {
            Texture2D diffuse = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "Boy01_diffuse.jpg");
            if (diffuse == null)
            {
                Debug.LogWarning("Relic Stack: colour map missing in " + TextureFolder + ", Aj stays white");
                return;
            }

            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) throw new System.Exception("Universal Render Pipeline/Lit shader not found");

            EnsureFolder(MaterialFolder);
            var importer = (ModelImporter)AssetImporter.GetAtPath(CharacterPath);
            foreach (Material source in AssetDatabase.LoadAllAssetsAtPath(CharacterPath).OfType<Material>().ToArray())
            {
                string path = MaterialFolder + source.name + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(lit);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = lit;
                mat.SetColor("_BaseColor", Color.white);
                mat.SetTexture("_BaseMap", diffuse);
                EditorUtility.SetDirty(mat);
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), source.name), mat);
            }
            importer.SaveAndReimport();
        }

        /// Uses the character's avatar, and removes root motion so the game (not the animation) moves the runner.
        private static AnimationClip ConfigureMotion(string name, Avatar avatar, bool loop)
        {
            string path = ModelFolder + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;
            importer.importAnimation = true;

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.loopTime = loop;
                clip.loopPose = loop;
                clip.lockRootPositionXZ = true;
                clip.lockRootHeightY = true;
                clip.lockRootRotation = true;
                clip.keepOriginalPositionXZ = true;
                clip.keepOriginalPositionY = true;
                clip.keepOriginalOrientation = true;
            }
            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            AnimationClip result = AssetDatabase.LoadAllAssetRepresentationsAtPath(path)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (result == null) throw new System.Exception("No animation clip found in " + path);
            return result;
        }

        // ---------- Controller ----------

        private static AnimatorController CreateController(AnimationClip run, AnimationClip jump, AnimationClip crouch,
                                                           AnimationClip walk, AnimationClip wave)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Airborne", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Sliding", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Walking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Jump", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Wave", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState runState = sm.AddState("Run");
            runState.motion = run;
            sm.defaultState = runState;

            AnimatorState jumpState = sm.AddState("Jump");
            jumpState.motion = jump;
            AnimatorState slideState = sm.AddState("Slide");
            slideState.motion = crouch;
            AnimatorState walkState = sm.AddState("Walk");
            walkState.motion = walk;
            AnimatorState waveState = sm.AddState("Wave");
            waveState.motion = wave;
            // No Mixamo hit reaction was downloaded, so Hit plays the crouch motion briefly.
            AnimatorState hitState = sm.AddState("Hit");
            hitState.motion = crouch;

            AnimatorStateTransition toJump = sm.AddAnyStateTransition(jumpState);
            toJump.AddCondition(AnimatorConditionMode.If, 0f, "Jump");
            toJump.hasExitTime = false;
            toJump.duration = 0.05f;

            AnimatorStateTransition land = jumpState.AddTransition(runState);
            land.AddCondition(AnimatorConditionMode.IfNot, 0f, "Airborne");
            land.hasExitTime = false;
            land.duration = 0.1f;

            AnimatorStateTransition toSlide = runState.AddTransition(slideState);
            toSlide.AddCondition(AnimatorConditionMode.If, 0f, "Sliding");
            toSlide.hasExitTime = false;
            toSlide.duration = 0.05f;

            AnimatorStateTransition getUp = slideState.AddTransition(runState);
            getUp.AddCondition(AnimatorConditionMode.IfNot, 0f, "Sliding");
            getUp.hasExitTime = false;
            getUp.duration = 0.1f;

            AnimatorStateTransition toWalk = runState.AddTransition(walkState);
            toWalk.AddCondition(AnimatorConditionMode.If, 0f, "Walking");
            toWalk.hasExitTime = false;
            toWalk.duration = 0.2f;

            AnimatorStateTransition stopWalk = walkState.AddTransition(runState);
            stopWalk.AddCondition(AnimatorConditionMode.IfNot, 0f, "Walking");
            stopWalk.hasExitTime = false;
            stopWalk.duration = 0.2f;

            AnimatorStateTransition toWave = sm.AddAnyStateTransition(waveState);
            toWave.AddCondition(AnimatorConditionMode.If, 0f, "Wave");
            toWave.hasExitTime = false;
            toWave.duration = 0.1f;

            AnimatorStateTransition endWave = waveState.AddTransition(runState);
            endWave.hasExitTime = true;
            endWave.exitTime = 1f;
            endWave.duration = 0.1f;

            AnimatorStateTransition toHit = sm.AddAnyStateTransition(hitState);
            toHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            toHit.hasExitTime = false;
            toHit.duration = 0.03f;

            AnimatorStateTransition recover = hitState.AddTransition(runState);
            recover.hasExitTime = true;
            recover.exitTime = 0.25f;
            recover.duration = 0.1f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ---------- Prefab ----------

        /// The runner root holds the Animator and the game script. Aj is a child, so the animation
        /// moves his bones while RunnerController moves the root.
        private static void BuildPrefab(Avatar avatar, AnimatorController controller)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
            {
                AssetDatabase.DeleteAsset(PrefabPath);
            }

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPath);
            var root = new GameObject("Runner");
            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = avatar;
            animator.applyRootMotion = false;

            GameObject body = (GameObject)PrefabUtility.InstantiatePrefab(model);
            body.name = "Aj";
            body.transform.SetParent(root.transform, false);

            root.AddComponent<RunnerController>();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }

        // ---------- Folders ----------

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
