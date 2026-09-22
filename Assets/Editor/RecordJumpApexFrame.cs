using UnityEditor;
using UnityEngine;
using System.IO;
public class RecordJumpApexFrame : EditorWindow
{
    // Menu Item to record jump apex frame for selected clips
    [MenuItem("Tools/Record Jump Apex Frame For Selected Clips")]
    static void RecordApex()
    {
        // Loop over all selected objects
        foreach (Object obj in Selection.objects)
        {
            // Cast to AnimationClip
            AnimationClip clip = obj as AnimationClip;
            if (clip == null) continue;

            // Get the RootT.y curve binding
            EditorCurveBinding binding = FindRootTYBinding(clip);
            if (binding.Equals(default(EditorCurveBinding)))
            {
                Debug.LogWarning($"{clip.name}: no RootT.y curve found, skipped.");
                continue;
            }

            // Get the animation curve for the RootT.y property
            AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
            Keyframe[] keys = curve.keys;

            // Find the keyframe with the highest Y value = the apex
            int apexIndex = 0;
            float apexValue = keys[0].value;
            for (int i = 1; i < keys.Length; i++)
            {
                if (keys[i].value > apexValue)
                {
                    apexValue = keys[i].value;
                    apexIndex = i;
                }
            }

            // Calculate the apex time and frame
            float apexTime = keys[apexIndex].time;
            float clipFrameRate = clip.frameRate;
            int apexFrame = Mathf.RoundToInt(apexTime * clipFrameRate);

            // Save the apex data
            SaveApexData(clip.name, apexFrame, apexTime, apexValue);

            Debug.Log($"{clip.name}: apex at frame {apexFrame} (t={apexTime:F3}s, y={apexValue:F3})");
        }
    }

    static void SaveApexData(string clipName, int apexFrame, float apexTime, float apexValue)
    {
        // Set the path to the JSON file
        string path = "Assets/JumpApexData.json";
        JumpApexDatabase db;

        if (File.Exists(path))
        {   
            // Read the existing JSON file
            string existingJson = File.ReadAllText(path);
            db = JsonUtility.FromJson<JumpApexDatabase>(existingJson);
        }
        else
        {
            // Create a new database
            db = new JumpApexDatabase();
        }

        // Set the entry for the clip
        db.SetEntry(clipName, apexFrame, apexTime, apexValue);

        // Write the database to the JSON file
        string json = JsonUtility.ToJson(db, true);
        File.WriteAllText(path, json);
        AssetDatabase.Refresh();
    }

    static EditorCurveBinding FindRootTYBinding(AnimationClip clip)
    {
        // Get all curve bindings for the clip
        foreach (var b in AnimationUtility.GetCurveBindings(clip))
        {
            // Check if the property name is "RootT.y"
            if (b.propertyName == "RootT.y") return b;
        }
        
        // Return default if no binding found
        return default(EditorCurveBinding);
    }
}

// Represents a single jump apex entry
[System.Serializable]
public class JumpApexEntry
{
    public string clipName;
    public int apexFrame;
    public float apexTime;
    public float apexHeight;
}

// Represents the database of jump apex entries
[System.Serializable]
public class JumpApexDatabase
{
    public System.Collections.Generic.List<JumpApexEntry> entries = new System.Collections.Generic.List<JumpApexEntry>();

    // Set or update an entry for a clip
    public void SetEntry(string clipName, int frame, float time, float height)
    {
        var existing = entries.Find(e => e.clipName == clipName);
        if (existing != null)
        {
            existing.apexFrame = frame;
            existing.apexTime = time;
            existing.apexHeight = height;
        }
        else
        {
            entries.Add(new JumpApexEntry { clipName = clipName, apexFrame = frame, apexTime = time, apexHeight = height });
        }
    }

    public JumpApexEntry GetEntry(string clipName)
    {
        return entries.Find(e => e.clipName == clipName);
    }
}