using UnityEngine;
using UnityEditor;

public class AnimationCurveOffsetTool : EditorWindow
{
    private AnimationClip targetClip;
    private string propertyName = "RootT.z"; // Default to Root T.z or leave blank for all curves
    private float offsetValue = -1.92977f;

    [MenuItem("Tools/Animation Curve Offset Tool")]
    public static void ShowWindow()
    {
        GetWindow<AnimationCurveOffsetTool>("Curve Offset Tool");
    }

    private void OnGUI()
    {
        GUILayout.Space(10);
        GUILayout.Label("Animation Curve Precision Offset Tool", EditorStyles.boldLabel);
        GUILayout.Space(5);

        // Editable fields right inside the Unity Editor window
        targetClip = (AnimationClip)EditorGUILayout.ObjectField("Animation Clip", targetClip, typeof(AnimationClip), false);
        propertyName = EditorGUILayout.TextField("Property Filter", propertyName);
        offsetValue = EditorGUILayout.FloatField("Offset Value (X)", offsetValue);

        GUILayout.Space(15);

        if (GUILayout.Button("Apply Precision Offset", GUILayout.Height(30)))
        {
            if (targetClip == null)
            {
                EditorUtility.DisplayDialog("Error", "Please assign an Animation Clip first!", "OK");
                return;
            }

            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(targetClip);
            bool found = false;

            foreach (var binding in bindings)
            {
                // If propertyName is empty, it applies to all curves. Otherwise, it filters by name.
                if (string.IsNullOrEmpty(propertyName) || binding.propertyName.Contains(propertyName))
                {
                    AnimationCurve curve = AnimationUtility.GetEditorCurve(targetClip, binding);
                    Keyframe[] keys = curve.keys;

                    for (int i = 0; i < keys.Length; i++)
                    {
                        keys[i].value += offsetValue; // Applies: new value = old value + x
                    }

                    curve.keys = keys;
                    AnimationUtility.SetEditorCurve(targetClip, binding, curve);
                    found = true;
                    Debug.Log($"Applied offset {offsetValue} to {keys.Length} keys on: {binding.propertyName}");
                }
            }

            if (!found)
            {
                Debug.LogWarning($"No matching property found for '{propertyName}' in this clip.");
            }
            else
            {
                AssetDatabase.SaveAssets();
                EditorUtility.DisplayDialog("Success", "Offset applied successfully to the curve!", "OK");
            }
        }
    }
}