using System.IO;
using UnityEditor;
using UnityEngine;

namespace EscapeTheFlood.Player.EditorTools
{
    /// <summary>
    /// Sets the Mixamo player FBXs to Humanoid and extracts each animation into its own .anim clip.
    /// Menu: Tools > Escape The Flood > Extract Mixamo Player Clips
    /// </summary>
    public static class MixamoClipExtractor
    {
        private const string SourceFolder = "Assets/Project/Animations/Player/Mixamo";
        private const string ClipFolder = "Assets/Project/Animations/Player/Clips";
        private const string FilePrefix = "Mixamo_";
        private const string ClipPrefix = "Player_";

        // Clips that play once instead of looping.
        private static readonly string[] OneShotClips = { "Jump" };

        [MenuItem("Tools/Escape The Flood/Extract Mixamo Player Clips")]
        public static void ExtractAll()
        {
            if (!AssetDatabase.IsValidFolder(ClipFolder))
            {
                Directory.CreateDirectory(ClipFolder);
                AssetDatabase.Refresh();
            }

            string[] guids = AssetDatabase.FindAssets("t:Model", new[] { SourceFolder });
            int extracted = 0;

            foreach (string guid in guids)
            {
                string fbxPath = AssetDatabase.GUIDToAssetPath(guid);
                string baseName = GetBaseName(fbxPath);

                if (!ConfigureImporter(fbxPath, baseName))
                {
                    continue;
                }

                if (ExtractClip(fbxPath, baseName))
                {
                    extracted++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[MixamoClipExtractor] Extracted {extracted} clip(s) to {ClipFolder}");
        }

        private static string GetBaseName(string fbxPath)
        {
            string name = Path.GetFileNameWithoutExtension(fbxPath);
            return name.StartsWith(FilePrefix) ? name.Substring(FilePrefix.Length) : name;
        }

        private static bool IsOneShot(string baseName)
        {
            foreach (string oneShot in OneShotClips)
            {
                if (oneShot == baseName) return true;
            }
            return false;
        }

        private static bool ConfigureImporter(string fbxPath, string baseName)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[MixamoClipExtractor] No ModelImporter for {fbxPath}");
                return false;
            }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;

            bool loop = !IsOneShot(baseName);
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.name = baseName;
                clip.loopTime = loop;
                clip.loopPose = loop;

                // Movement is driven by PlayerMovement, so keep root motion baked into the pose.
                clip.lockRootRotation = true;
                clip.keepOriginalOrientation = true;
                clip.lockRootPositionXZ = true;
                clip.keepOriginalPositionXZ = true;
                clip.keepOriginalPositionY = true;

                // Loops stay on the spot vertically; the jump keeps its hop so it reads visually.
                clip.lockRootHeightY = loop;
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            return true;
        }

        private static bool ExtractClip(string fbxPath, string baseName)
        {
            AnimationClip source = null;
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    source = clip;
                    break;
                }
            }

            if (source == null)
            {
                Debug.LogWarning($"[MixamoClipExtractor] No animation clip found in {fbxPath}");
                return false;
            }

            string clipPath = $"{ClipFolder}/{ClipPrefix}{baseName}.anim";
            AnimationClip existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);

            if (existing != null)
            {
                // Overwrite in place so references (Animator states) keep the same GUID.
                EditorUtility.CopySerialized(source, existing);
                existing.name = ClipPrefix + baseName;
                EditorUtility.SetDirty(existing);
            }
            else
            {
                AnimationClip copy = new AnimationClip();
                EditorUtility.CopySerialized(source, copy);
                copy.name = ClipPrefix + baseName;
                AssetDatabase.CreateAsset(copy, clipPath);
            }

            return true;
        }
    }
}
