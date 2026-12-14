#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

public class ContactCurveDebugger : AssetPostprocessor
{
    private void OnPostprocessGameObjectWithAnimatedUserProperties(
        GameObject go,
        EditorCurveBinding[] bindings)
    {
        foreach (EditorCurveBinding binding in bindings)
        {
            Debug.Log(
                $"Animated Custom Property:\n" +
                $"GameObject: {go.name}\n" +
                $"Path: '{binding.path}'\n" +
                $"Type: {binding.type}\n" +
                $"Property: '{binding.propertyName}'"
            );
        }
    }
}

#endif