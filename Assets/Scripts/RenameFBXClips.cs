using UnityEngine;
using UnityEditor;
using System.IO;

public class RenameFBXClips : EditorWindow
{
    [MenuItem("Tools/Rename FBX Clips to File Name")]
    public static void RenameClips()
    {
        // Get all selected objects in the Project window
        Object[] selectedObjects = Selection.GetFiltered<Object>(SelectionMode.DeepAssets);
        int changedCount = 0;

        foreach (Object obj in selectedObjects)
        {
            string assetPath = AssetDatabase.GetAssetPath(obj);
            
            // Check if the asset is an FBX file
            if (string.IsNullOrEmpty(assetPath) || !assetPath.ToLower().EndsWith(".fbx"))
                continue;

            // Load all sub-assets inside the FBX (including the animation clips)
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            string fileName = Path.GetFileNameWithoutExtension(assetPath);

            ModelImporter modelImporter = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (modelImporter == null) continue;

            // Get the current clip animations setup
            ModelImporterClipAnimation[] clipAnimations = modelImporter.clipAnimations;

            // If the clips array is empty, populate it from the default take
            if (clipAnimations.Length == 0)
            {
                clipAnimations = modelImporter.defaultClipAnimations;
            }

            bool modified = false;
            foreach (var clip in clipAnimations)
            {
                // Target only the default "Unreal Take" name
                if (clip.name == "Unreal Take")
                {
                    clip.name = fileName;
                    modified = true;
                }
            }

            if (modified)
            {
                // Apply changes and reimport the asset
                modelImporter.clipAnimations = clipAnimations;
                modelImporter.SaveAndReimport();
                changedCount++;
            }
        }

        Debug.Log($"Successfully renamed clips in {changedCount} FBX files.");
    }
}
