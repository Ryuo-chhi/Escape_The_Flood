using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace EscapeTheFlood.Enemy.EditorTools
{
    /// <summary>
    /// Configures the imported stylized shark FBX, builds its URP Lit materials and Animator Controller,
    /// and updates Shark_Root.prefab while preserving scene prefab overrides on SharkAI.
    /// Menu: Tools > Escape The Flood > Setup New Stylized Shark
    /// </summary>
    public static class SharkSetupBuilder
    {
        private const string ModelPath = "Assets/Project/Models/Characters/Shark_GreatWhite.fbx";
        private const string TexturePath = "Assets/Project/Textures/Characters/Body.002-color.png";
        private const string MaterialFolder = "Assets/Project/Materials/Enemy/StylizedShark";
        private const string ControllerFolder = "Assets/Project/Animations/Enemy";
        private const string ControllerPath = "Assets/Project/Animations/Enemy/SharkAnimator.controller";
        private const string MaskPath = "Assets/Project/Animations/Enemy/SharkHeadJawMask.mask";
        private const string SharkPrefabPath = "Assets/Project/Prefabs/Enemy/Shark_Root.prefab";

        private const string ModelInstanceName = "Shark_GreatWhite";
        private const float TargetBodyLength = 7.0f;

        private static readonly HashSet<string> LoopingClipNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Shark Swim",
            "Shark Swim.001",
            "Shark_Swim.L",
            "Shark_Swim.R",
            "Idle.001",
            "Idle.002"
        };

        private readonly struct MaterialSpec
        {
            public readonly string SlotName;
            public readonly Color BaseColor;
            public readonly float Smoothness;
            public readonly bool UseBodyTexture;

            public MaterialSpec(string slotName, Color baseColor, float smoothness, bool useBodyTexture = false)
            {
                SlotName = slotName;
                BaseColor = baseColor;
                Smoothness = smoothness;
                UseBodyTexture = useBodyTexture;
            }
        }

        private static readonly MaterialSpec[] MaterialSpecs =
        {
            new MaterialSpec("Body", Color.white, 0.30f, useBodyTexture: true),
            new MaterialSpec("Body.002", new Color(0.165f, 0.167f, 0.220f, 1f).gamma, 0.30f),
            new MaterialSpec("Mouth.002", new Color(0.208f, 0.039f, 0.043f, 1f).gamma, 0.35f),
            new MaterialSpec("Eyes.001", new Color(0.040f, 0.040f, 0.040f, 1f).gamma, 0.85f),
            new MaterialSpec("Jaw.001", new Color(0.801f, 0.380f, 0.427f, 1f).gamma, 0.35f),
            new MaterialSpec("Teeth.001", new Color(0.800f, 0.666f, 0.575f, 1f).gamma, 0.50f)
        };

        [MenuItem("Tools/Escape The Flood/Setup New Stylized Shark")]
        public static void Setup()
        {
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            if (fbxAsset == null)
            {
                Debug.LogError($"[SharkSetupBuilder] Model not found at '{ModelPath}'.");
                return;
            }

            Texture2D bodyTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
            if (bodyTexture == null)
            {
                Debug.LogWarning($"[SharkSetupBuilder] Body texture not found at '{TexturePath}'. 'Body' material will use white.");
            }

            EnsureFolder(MaterialFolder);
            EnsureFolder(ControllerFolder);

            Dictionary<string, Material> materials = CreateOrUpdateMaterials(bodyTexture);
            if (!ConfigureModelImporter(materials))
            {
                return;
            }

            fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            AnimatorController controller = BuildAnimatorController(fbxAsset, out List<string> foundClips);
            if (controller == null)
            {
                return;
            }

            if (!UpdateSharkPrefab(controller, out float yawApplied, out float finalLength))
            {
                return;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"<color=cyan><b>[SharkSetupBuilder] Setup complete!</b></color>\n" +
                $"• Clips found ({foundClips.Count}): {string.Join(", ", foundClips)}\n" +
                $"• Model yaw offset applied: {yawApplied:F0}° | Normalized body length: {finalLength:F2}m\n" +
                $"• Animator Controller: {ControllerPath}\n" +
                $"• Avatar Mask: {MaskPath} (BiteLayer masked to head & jaws so tail keeps swimming cleanly)\n" +
                $"• Updated Prefab: {SharkPrefabPath}\n" +
                $"Next: Enter Play Mode in Shark_Test or Main to verify swimming and bite animations."
            );
        }

        private static Dictionary<string, Material> CreateOrUpdateMaterials(Texture2D bodyTexture)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                urpLit = Shader.Find("Standard");
                Debug.LogWarning("[SharkSetupBuilder] 'Universal Render Pipeline/Lit' shader not found; falling back to Standard.");
            }

            var result = new Dictionary<string, Material>(MaterialSpecs.Length);

            foreach (MaterialSpec spec in MaterialSpecs)
            {
                string matPath = $"{MaterialFolder}/{spec.SlotName}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(urpLit) { name = spec.SlotName };
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else if (mat.shader != urpLit)
                {
                    mat.shader = urpLit;
                }

                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", spec.BaseColor);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", spec.BaseColor);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", spec.Smoothness);

                if (spec.UseBodyTexture && bodyTexture != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", bodyTexture);
                    if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", bodyTexture);
                }

                EditorUtility.SetDirty(mat);
                result[spec.SlotName] = mat;
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        private static bool ConfigureModelImporter(Dictionary<string, Material> materials)
        {
            ModelImporter importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[SharkSetupBuilder] Could not get ModelImporter for '{ModelPath}'.");
                return false;
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;

            foreach (KeyValuePair<string, Material> kvp in materials)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kvp.Key), kvp.Value);
            }

            ModelImporterClipAnimation[] clips = importer.clipAnimations != null && importer.clipAnimations.Length > 0
                ? importer.clipAnimations
                : importer.defaultClipAnimations;

            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    string clipName = clips[i].name != null ? clips[i].name.Trim() : string.Empty;
                    clips[i].loopTime = LoopingClipNames.Contains(clipName);
                }
                importer.clipAnimations = clips;
            }

            importer.SaveAndReimport();
            return true;
        }

        private static AvatarMask BuildHeadJawAvatarMask(GameObject fbxAsset)
        {
            if (AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath) != null)
            {
                AssetDatabase.DeleteAsset(MaskPath);
            }

            AvatarMask mask = new AvatarMask();
            mask.AddTransformPath(fbxAsset.transform, true);

            int activeCount = 0;
            var allPaths = new List<string>(mask.transformCount);
            for (int i = 0; i < mask.transformCount; i++)
            {
                string path = mask.GetTransformPath(i);
                allPaths.Add(path);
                bool isActive = string.Equals(path, "Shark Rig/Main Control/Spine 2", StringComparison.OrdinalIgnoreCase)
                    || path.StartsWith("Shark Rig/Main Control/Spine 2/", StringComparison.OrdinalIgnoreCase);
                mask.SetTransformActive(i, isActive);
                if (isActive) activeCount++;
            }

            if (activeCount < 4)
            {
                Debug.LogWarning(
                    $"[SharkSetupBuilder] Expected >= 4 active head/jaw paths in AvatarMask, matched {activeCount}. " +
                    $"Paths: [{string.Join(", ", allPaths)}]"
                );
            }

            AssetDatabase.CreateAsset(mask, MaskPath);
            EditorUtility.SetDirty(mask);
            AssetDatabase.SaveAssets();
            return mask;
        }

        private static AnimatorController BuildAnimatorController(GameObject fbxAsset, out List<string> foundClips)
        {
            foundClips = new List<string>();
            AnimationClip swimClip = null;
            AnimationClip biteClip = null;

            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(ModelPath);
            foreach (UnityEngine.Object asset in assets)
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__", StringComparison.Ordinal))
                {
                    foundClips.Add(clip.name);
                    string trimmed = clip.name.Trim();
                    if (string.Equals(trimmed, "Shark Swim", StringComparison.OrdinalIgnoreCase))
                    {
                        swimClip = clip;
                    }
                    else if (string.Equals(trimmed, "Shark Bite", StringComparison.OrdinalIgnoreCase))
                    {
                        biteClip = clip;
                    }
                }
            }

            if (swimClip == null || biteClip == null)
            {
                Debug.LogError(
                    $"[SharkSetupBuilder] Missing required clips in '{ModelPath}'. " +
                    $"Need 'Shark Swim' and 'Shark Bite'. Found: [{string.Join(", ", foundClips)}]"
                );
                return null;
            }

            AvatarMask headJawMask = BuildHeadJawAvatarMask(fbxAsset);

            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath) != null)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = "SwimSpeed",
                type = AnimatorControllerParameterType.Float,
                defaultFloat = 1.0f
            });
            controller.AddParameter("Bite", AnimatorControllerParameterType.Trigger);

            // Layer 0 (Base Layer): continuous swimming tail + body sway
            AnimatorStateMachine baseRoot = controller.layers[0].stateMachine;
            AnimatorState swimState = baseRoot.AddState("Swim");
            swimState.motion = swimClip;
            swimState.speed = 1.0f;
            swimState.speedParameterActive = true;
            swimState.speedParameter = "SwimSpeed";
            baseRoot.defaultState = swimState;

            ChildAnimatorState[] baseStates = baseRoot.states;
            for (int i = 0; i < baseStates.Length; i++)
            {
                if (baseStates[i].state == swimState) baseStates[i].position = new Vector3(300f, 100f, 0f);
            }
            baseRoot.states = baseStates;
            baseRoot.entryPosition = new Vector3(60f, 100f, 0f);
            baseRoot.anyStatePosition = new Vector3(300f, -20f, 0f);

            // Layer 1 (BiteLayer): masked to Spine 2 -> Head/Jaws so Spine 1/Tail never flips
            controller.AddLayer("BiteLayer");
            AnimatorControllerLayer[] layers = controller.layers;
            layers[1].defaultWeight = 1.0f;
            layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
            layers[1].avatarMask = headJawMask;
            controller.layers = layers;

            AnimatorStateMachine biteRoot = controller.layers[1].stateMachine;

            AnimatorState emptyState = biteRoot.AddState("Empty");
            emptyState.motion = null;
            emptyState.writeDefaultValues = false;

            AnimatorState biteState = biteRoot.AddState("Bite");
            biteState.motion = biteClip;
            biteState.speed = 1.2f;
            biteState.writeDefaultValues = false;

            biteRoot.defaultState = emptyState;

            ChildAnimatorState[] biteStates = biteRoot.states;
            for (int i = 0; i < biteStates.Length; i++)
            {
                if (biteStates[i].state == emptyState) biteStates[i].position = new Vector3(300f, 100f, 0f);
                else if (biteStates[i].state == biteState) biteStates[i].position = new Vector3(580f, 100f, 0f);
            }
            biteRoot.states = biteStates;
            biteRoot.entryPosition = new Vector3(60f, 100f, 0f);
            biteRoot.anyStatePosition = new Vector3(580f, -20f, 0f);

            AnimatorStateTransition toBite = biteRoot.AddAnyStateTransition(biteState);
            toBite.canTransitionToSelf = false;
            toBite.hasExitTime = false;
            toBite.hasFixedDuration = true;
            toBite.duration = 0.08f;
            toBite.AddCondition(AnimatorConditionMode.If, 0f, "Bite");

            AnimatorStateTransition backToEmpty = biteState.AddTransition(emptyState);
            backToEmpty.hasExitTime = true;
            backToEmpty.exitTime = 0.90f;
            backToEmpty.hasFixedDuration = true;
            backToEmpty.duration = 0.15f;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static bool UpdateSharkPrefab(AnimatorController controller, out float yawApplied, out float finalLength)
        {
            yawApplied = 0f;
            finalLength = TargetBodyLength;

            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(SharkPrefabPath);
            if (prefabRoot == null)
            {
                Debug.LogError($"[SharkSetupBuilder] Failed to load prefab at '{SharkPrefabPath}'.");
                return false;
            }

            try
            {
                SharkAI sharkAI = prefabRoot.GetComponentInChildren<SharkAI>(true);
                if (sharkAI == null)
                {
                    Debug.LogError($"[SharkSetupBuilder] No SharkAI component found inside '{SharkPrefabPath}'.");
                    return false;
                }

                // Preserve aiObj and its SharkAI + BoxCollider components so scene overrides stay intact.
                GameObject aiObj = sharkAI.gameObject;

                MeshFilter legacyMeshFilter = aiObj.GetComponent<MeshFilter>();
                if (legacyMeshFilter != null) UnityEngine.Object.DestroyImmediate(legacyMeshFilter);

                MeshRenderer legacyMeshRenderer = aiObj.GetComponent<MeshRenderer>();
                if (legacyMeshRenderer != null) UnityEngine.Object.DestroyImmediate(legacyMeshRenderer);

                aiObj.transform.localRotation = Quaternion.identity;

                Transform existingModel = aiObj.transform.Find(ModelInstanceName);
                if (existingModel != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingModel.gameObject);
                }

                GameObject modelInstance = PrefabUtility.InstantiatePrefab(fbxAsset, aiObj.transform) as GameObject;
                if (modelInstance == null)
                {
                    Debug.LogError($"[SharkSetupBuilder] Failed to instantiate '{ModelPath}' inside prefab.");
                    return false;
                }

                modelInstance.name = ModelInstanceName;
                modelInstance.transform.localPosition = Vector3.zero;
                modelInstance.transform.localRotation = Quaternion.identity;
                modelInstance.transform.localScale = Vector3.one;

                // 1. Orient nose toward +Z using Head and Tail bones.
                yawApplied = ComputeSnapYawToForwardZ(aiObj.transform, modelInstance.transform);
                modelInstance.transform.localRotation = Quaternion.Euler(0f, yawApplied, 0f);

                // 2. Enable updateWhenOffscreen and compute local bounds in aiObj space.
                SkinnedMeshRenderer[] renderers = modelInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                foreach (SkinnedMeshRenderer smr in renderers)
                {
                    smr.updateWhenOffscreen = true;
                }

                if (TryComputeBoundsInTargetSpace(aiObj.transform, renderers, out Bounds localBounds))
                {
                    float currentLength = Mathf.Max(localBounds.size.x, localBounds.size.z);
                    if (currentLength > 0.01f)
                    {
                        float scaleFactor = TargetBodyLength / currentLength;
                        modelInstance.transform.localScale = Vector3.one * scaleFactor;
                    }
                }

                // 3. Recompute bounds after scaling and center visual mesh at aiObj origin.
                if (TryComputeBoundsInTargetSpace(aiObj.transform, renderers, out localBounds))
                {
                    modelInstance.transform.localPosition -= localBounds.center;
                    TryComputeBoundsInTargetSpace(aiObj.transform, renderers, out localBounds);
                    finalLength = Mathf.Max(localBounds.size.x, localBounds.size.z);

                    BoxCollider box = aiObj.GetComponent<BoxCollider>();
                    if (box != null)
                    {
                        box.isTrigger = true;
                        box.center = localBounds.center;
                        box.size = localBounds.size;
                    }
                }

                // 4. Configure Animator on the model root.
                Animator animator = modelInstance.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = modelInstance.AddComponent<Animator>();
                }
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;

                // 5. Wire SharkAI references via SerializedObject.
                SkinnedMeshRenderer primaryRenderer = FindPrimaryRenderer(renderers);
                SerializedObject so = new SerializedObject(sharkAI);
                SetObjectProp(so, "sharkAnimator", animator);
                SetObjectProp(so, "sharkRenderer", primaryRenderer);
                SetObjectProp(so, "sharkModel", null);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, SharkPrefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static float ComputeSnapYawToForwardZ(Transform aiSpace, Transform modelRoot)
        {
            Transform head = FindDescendantByName(modelRoot, "Head");
            Transform tail = FindDescendantByName(modelRoot, "Tail.003") ?? FindDescendantByName(modelRoot, "Tail");
            if (head == null || tail == null)
            {
                Debug.LogWarning("[SharkSetupBuilder] Could not find 'Head'/'Tail' bones; keeping 0° yaw offset.");
                return 0f;
            }

            Vector3 noseDir = aiSpace.InverseTransformDirection(head.position - tail.position);
            noseDir.y = 0f;
            if (noseDir.sqrMagnitude < 0.0001f)
            {
                return 0f;
            }

            if (Mathf.Abs(noseDir.z) >= Mathf.Abs(noseDir.x))
            {
                return noseDir.z >= 0f ? 0f : 180f;
            }

            return noseDir.x > 0f ? -90f : 90f;
        }

        private static Transform FindDescendantByName(Transform root, string targetName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (string.Equals(t.name, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    return t;
                }
            }
            return null;
        }

        private static bool TryComputeBoundsInTargetSpace(
            Transform targetSpace,
            SkinnedMeshRenderer[] renderers,
            out Bounds result)
        {
            result = default;
            bool hasAny = false;
            Matrix4x4 worldToTarget = targetSpace.worldToLocalMatrix;

            foreach (SkinnedMeshRenderer smr in renderers)
            {
                if (smr == null) continue;

                Bounds sourceBounds;
                Matrix4x4 toWorld;
                if (smr.bounds.size.sqrMagnitude > 0.0001f)
                {
                    sourceBounds = smr.bounds;
                    toWorld = Matrix4x4.identity;
                }
                else if (smr.sharedMesh != null)
                {
                    sourceBounds = smr.sharedMesh.bounds;
                    toWorld = smr.transform.localToWorldMatrix;
                }
                else
                {
                    continue;
                }

                Matrix4x4 matrix = worldToTarget * toWorld;
                Vector3 c = sourceBounds.center;
                Vector3 e = sourceBounds.extents;

                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 corner = matrix.MultiplyPoint3x4(c + new Vector3(e.x * sx, e.y * sy, e.z * sz));
                            if (!hasAny)
                            {
                                result = new Bounds(corner, Vector3.zero);
                                hasAny = true;
                            }
                            else
                            {
                                result.Encapsulate(corner);
                            }
                        }
                    }
                }
            }

            return hasAny;
        }

        private static SkinnedMeshRenderer FindPrimaryRenderer(SkinnedMeshRenderer[] renderers)
        {
            SkinnedMeshRenderer best = null;
            float bestVolume = -1f;

            foreach (SkinnedMeshRenderer smr in renderers)
            {
                if (smr == null) continue;
                if (string.Equals(smr.gameObject.name, "Shark", StringComparison.OrdinalIgnoreCase))
                {
                    return smr;
                }

                Vector3 s = smr.bounds.size;
                float vol = s.x * s.y * s.z;
                if (vol > bestVolume)
                {
                    bestVolume = vol;
                    best = smr;
                }
            }

            return best;
        }

        private static void SetObjectProp(SerializedObject so, string propName, UnityEngine.Object value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
            }
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
