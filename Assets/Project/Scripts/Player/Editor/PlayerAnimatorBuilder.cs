using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EscapeTheFlood.Player.EditorTools
{
    /// <summary>
    /// Builds the player Animator Controller from the extracted Mixamo clips and assigns it to the player prefab.
    /// Parameters match what PlayerMovement sends: Speed (float), IsGrounded (bool), IsSwimming (bool).
    /// Menu: Tools > Escape The Flood > Build Player Animator
    /// </summary>
    public static class PlayerAnimatorBuilder
    {
        private const string ControllerPath = "Assets/Project/Animations/Player/PlayerAnimator.controller";
        private const string ClipFolder = "Assets/Project/Animations/Player/Clips";
        private const string PlayerPrefabPath = "Assets/Project/Prefabs/Player/Player Variant.prefab";

        // Match PlayerMovement's moveSpeed / swimSpeed so full stick input lands on the last clip.
        private const float RunSpeed = 6.5f;
        private const float WalkSpeed = RunSpeed * 0.5f;
        private const float SwimSpeed = 5f;

        // The Mixamo swim clip is already horizontal, so the procedural forward tilt is no longer needed.
        private const float SwimForwardTiltWithClip = 0f;

        // The jump clip crouches until ~25% and takes off at ~30%. We only enter Jump once already airborne,
        // so skip the crouch, and slow it so its air time (~0.7s) matches PlayerMovement's jump (~1.1s).
        private const float JumpTakeoffOffset = 0.3f;
        private const float JumpPlaybackSpeed = 0.65f;

        [MenuItem("Tools/Escape The Flood/Build Player Animator")]
        public static void Build()
        {
            AnimationClip idle = LoadClip("Idle");
            AnimationClip walk = LoadClip("Walking");
            AnimationClip run = LoadClip("Running");
            AnimationClip jump = LoadClip("Jump");
            AnimationClip tread = LoadClip("TreadingWater");
            AnimationClip swim = LoadClip("Swimming");

            if (idle == null || walk == null || run == null || jump == null || tread == null || swim == null)
            {
                Debug.LogError("[PlayerAnimatorBuilder] Missing clips. Run 'Extract Mixamo Player Clips' first.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "IsGrounded",
                type = AnimatorControllerParameterType.Bool,
                defaultBool = true
            });
            controller.AddParameter("IsSwimming", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine root = controller.layers[0].stateMachine;

            // Ground: Idle -> Walk -> Run by Speed
            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree groundTree, 0);
            groundTree.blendType = BlendTreeType.Simple1D;
            groundTree.blendParameter = "Speed";
            groundTree.useAutomaticThresholds = false;
            groundTree.AddChild(idle, 0f);
            groundTree.AddChild(walk, WalkSpeed);
            groundTree.AddChild(run, RunSpeed);

            // Water: Treading Water -> Swimming by Speed
            AnimatorState swimming = controller.CreateBlendTreeInController("Swim", out BlendTree swimTree, 0);
            swimTree.blendType = BlendTreeType.Simple1D;
            swimTree.blendParameter = "Speed";
            swimTree.useAutomaticThresholds = false;
            swimTree.AddChild(tread, 0f);
            swimTree.AddChild(swim, SwimSpeed);

            AnimatorState airborne = root.AddState("Jump");
            airborne.motion = jump;
            airborne.speed = JumpPlaybackSpeed;

            root.defaultState = locomotion;
            PlaceStates(root, locomotion, airborne, swimming);

            // Locomotion <-> Jump
            AnimatorStateTransition toAir = MakeTransition(locomotion.AddTransition(airborne), 0.1f);
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            toAir.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSwimming");
            toAir.offset = JumpTakeoffOffset;

            AnimatorStateTransition landed = MakeTransition(airborne.AddTransition(locomotion), 0.15f);
            landed.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

            // Anything -> Swim when entering water
            AnimatorStateTransition toSwim = MakeTransition(root.AddAnyStateTransition(swimming), 0.25f);
            toSwim.canTransitionToSelf = false;
            toSwim.AddCondition(AnimatorConditionMode.If, 0f, "IsSwimming");

            // Jumping out of the water (Space at the surface) goes straight to Jump,
            // so the walk/run pose never shows above the water.
            AnimatorStateTransition leapOut = MakeTransition(swimming.AddTransition(airborne), 0.1f);
            leapOut.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSwimming");
            leapOut.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            leapOut.offset = JumpTakeoffOffset;

            // Only walk out of the water when actually standing on ground
            AnimatorStateTransition walkOut = MakeTransition(swimming.AddTransition(locomotion), 0.25f);
            walkOut.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSwimming");
            walkOut.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            AssignToPlayerPrefab(controller);
            Debug.Log($"[PlayerAnimatorBuilder] Built {ControllerPath} and assigned it to {PlayerPrefabPath}");
        }

        private static AnimationClip LoadClip(string name)
        {
            string path = $"{ClipFolder}/Player_{name}.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                Debug.LogError($"[PlayerAnimatorBuilder] Clip not found: {path}");
            }
            return clip;
        }

        private static AnimatorStateTransition MakeTransition(AnimatorStateTransition transition, float duration)
        {
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            return transition;
        }

        private static void PlaceStates(AnimatorStateMachine root, AnimatorState locomotion, AnimatorState airborne, AnimatorState swimming)
        {
            ChildAnimatorState[] states = root.states;
            for (int i = 0; i < states.Length; i++)
            {
                if (states[i].state == locomotion) states[i].position = new Vector3(300f, 100f, 0f);
                else if (states[i].state == airborne) states[i].position = new Vector3(300f, 220f, 0f);
                else if (states[i].state == swimming) states[i].position = new Vector3(580f, 100f, 0f);
            }
            root.states = states;
            root.anyStatePosition = new Vector3(580f, -20f, 0f);
            root.entryPosition = new Vector3(60f, 100f, 0f);
        }

        private static void AssignToPlayerPrefab(AnimatorController controller)
        {
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Animator animator = prefabRoot.GetComponentInChildren<Animator>();
                if (animator == null)
                {
                    animator = prefabRoot.AddComponent<Animator>();
                }

                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false; // PlayerMovement moves the CharacterController

                PlayerMovement movement = prefabRoot.GetComponent<PlayerMovement>();
                if (movement != null)
                {
                    SerializedObject so = new SerializedObject(movement);
                    SerializedProperty tilt = so.FindProperty("swimForwardTilt");
                    if (tilt != null)
                    {
                        tilt.floatValue = SwimForwardTiltWithClip;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }
    }
}
