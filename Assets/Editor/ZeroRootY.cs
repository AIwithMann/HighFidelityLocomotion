using UnityEditor;
using UnityEngine;

public class DetrendJumpY
{
    // The vertical offset that keeps the mesh from clipping underground,
    // determined empirically in-editor. Applied uniformly so every clip's
    // boundary value matches this same constant, preserving continuity
    // across Start -> Fall -> Land exactly as it did at 0.
    private const float GROUND_OFFSET = 0.96f;

    [MenuItem("Tools/Detrend RootT.y On Selected Clips")]
    static void DetrendSelected()
    {
        int count = 0;
        foreach (Object obj in Selection.objects)
        {
            AnimationClip clip = obj as AnimationClip;
            if (clip == null) continue;

            DetrendCurve(clip);
            count++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Done. Detrended {count} clip(s), offset to {GROUND_OFFSET}.");
    }

    static void DetrendCurve(AnimationClip clip)
    {
        EditorCurveBinding binding = FindRootTYBinding(clip);
        if (binding.Equals(default(EditorCurveBinding)))
        {
            Debug.LogWarning($"No RootT.y curve found on {clip.name} - skipped.");
            return;
        }

        AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
        Keyframe[] keys = curve.keys;

        if (keys.Length < 2)
        {
            Debug.LogWarning($"{clip.name} has fewer than 2 keyframes on RootT.y - skipped.");
            return;
        }

        float t0 = keys[0].time;
        float tN = keys[keys.Length - 1].time;
        float c0 = keys[0].value;
        float cN = keys[keys.Length - 1].value;
        float slope = (tN - t0) > 0f ? (cN - c0) / (tN - t0) : 0f;

        for (int i = 0; i < keys.Length; i++)
        {
            // Remove the straight-line trend connecting this clip's own
            // start and end values - this is what makes every clip's
            // residual naturally start and end at 0, regardless of its
            // original absolute height or net rise/fall.
            float linearValue = c0 + slope * (keys[i].time - t0);
            float residual = keys[i].value - linearValue;

            // Shift the zero-based residual up to the corrected ground
            // height. Since residual(0) == residual(N-1) == 0 before this
            // line, every clip now boundaries at exactly GROUND_OFFSET.
            keys[i].value = residual + GROUND_OFFSET;

            // Tangents lose the same slope the values did, so interpolation
            // between keyframes stays consistent with the detrended curve
            // instead of drifting back toward the original trend.
            keys[i].inTangent -= slope;
            keys[i].outTangent -= slope;
        }

        curve.keys = keys;
        AnimationUtility.SetEditorCurve(clip, binding, curve);
        EditorUtility.SetDirty(clip);

        Debug.Log($"Detrended {clip.name}: original range [{c0:F2} -> {cN:F2}], now boundaries at {GROUND_OFFSET}");
    }

    static EditorCurveBinding FindRootTYBinding(AnimationClip clip)
    {
        foreach (var b in AnimationUtility.GetCurveBindings(clip))
        {
            if (b.propertyName == "RootT.y")
                return b;
        }
        return default(EditorCurveBinding);
    }
}