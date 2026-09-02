using UnityEngine;
using UnityEditor;

public class BakeIntoPoseTool : EditorWindow
{
    [MenuItem("Tools/Animation/Bake Selected Clips Into Pose")]
    public static void BakeSelectedClips()
    {
        Object[] selectedObjects = Selection.objects;

        if (selectedObjects == null || selectedObjects.Length == 0)
        {
            Debug.LogWarning("No Animation Clips selected. Please select one or more Animation Clips in the Project view.");
            return;
        }

        int modifiedCount = 0;

        foreach (Object obj in selectedObjects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            
            // Ensure the asset path belongs to a model importer (e.g., .fbx, .obj)
            ModelImporter modelImporter = AssetImporter.GetAtPath(path) as ModelImporter;

            if (modelImporter != null)
            {
                ModelImporterClipAnimation[] clips = modelImporter.defaultClipAnimations;

                // Fallback to clipAnimations if defaultClipAnimations is empty
                if (clips == null || clips.Length == 0)
                {
                    clips = modelImporter.clipAnimations;
                }

                bool isModified = false;

                for (int i = 0; i < clips.Length; i++)
                {
                    // Enable 'Bake Into Pose' for Root Rotation
                    if (!clips[i].lockRootRotation)
                    {
                        clips[i].lockRootRotation = true;
                        isModified = true;
                    }

                    // Enable 'Bake Into Pose' for Root Transform Position (Y)
                    if (!clips[i].lockRootHeightY)
                    {
                        clips[i].lockRootHeightY = true;
                        isModified = true;
                    }
                }

                if (isModified)
                {
                    modelImporter.clipAnimations = clips;
                    modelImporter.SaveAndReimport();
                    modifiedCount++;
                }
            }
        }

        Debug.Log($"Successfully updated {modifiedCount} asset(s).");
    }
}