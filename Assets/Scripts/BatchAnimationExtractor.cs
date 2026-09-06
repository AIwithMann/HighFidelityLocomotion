using UnityEngine;
using UnityEditor;
using System.IO;

public class BatchAnimationExtractor
{
    [MenuItem("Tools/Extract Animations From Selection")]
    public static void ExtractAnimations()
    {
        Object[] selectedObjects = Selection.objects;
        int extractedCount = 0;

        foreach (Object obj in selectedObjects)
        {
            string assetPath = AssetDatabase.GetAssetPath(obj);

            if (string.IsNullOrEmpty(assetPath))
                continue;

            // Only process FBX files
            string extension = Path.GetExtension(assetPath).ToLowerInvariant();

            if (extension != ".fbx")
                continue;

            // Load all sub-assets contained in the FBX
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);

            string directory = Path.GetDirectoryName(assetPath);

            if (string.IsNullOrEmpty(directory))
                continue;

            foreach (Object subAsset in subAssets)
            {
                // Only process AnimationClips
                if (!(subAsset is AnimationClip))
                    continue;

                // Ignore Unity preview clips
                if (subAsset.name.StartsWith("__preview__"))
                    continue;

                AnimationClip sourceClip = (AnimationClip)subAsset;

                // Create a new standalone animation clip
                AnimationClip newClip = new AnimationClip();

                // Copy the animation data
                EditorUtility.CopySerialized(sourceClip, newClip);

                // Preserve the clip name
                newClip.name = sourceClip.name;

                // Create destination path
                string newClipPath = Path.Combine(
                    directory,
                    sourceClip.name + ".anim"
                );

                // Convert Windows path separators to Unity's format
                newClipPath = newClipPath.Replace("\\", "/");

                // Don't overwrite existing files
                newClipPath = AssetDatabase.GenerateUniqueAssetPath(newClipPath);

                // CORRECT ORDER:
                // CreateAsset(Object asset, string path)
                AssetDatabase.CreateAsset(newClip, newClipPath);

                extractedCount++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"Successfully extracted {extractedCount} animation clip(s)!"
        );
    }

    [MenuItem("Tools/Extract Animations From Selection", true)]
    private static bool ValidateExtractAnimations()
    {
        return Selection.objects != null &&
               Selection.objects.Length > 0;
    }
}