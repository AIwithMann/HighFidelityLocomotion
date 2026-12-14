#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class FootIKCurveGenerator
{
    // ============================================================
    // Curve names
    // ============================================================

    private const string LEFT_CURVE_NAME = "LeftFootIKWeight";
    private const string RIGHT_CURVE_NAME = "RightFootIKWeight";

    // ============================================================
    // Analysis settings
    // ============================================================

    // How many samples per second are taken from the animation.
    private const float SAMPLE_RATE = 60f;

    // Percentiles used to determine the "low" portion of the
    // foot's Y trajectory for THIS PARTICULAR CLIP.
    private const float HEIGHT_LOW_PERCENTILE = 10f;
    private const float HEIGHT_HIGH_PERCENTILE = 65f;

    // Used to determine what counts as relatively slow vertical
    // movement for THIS PARTICULAR CLIP.
    private const float VELOCITY_PERCENTILE = 75f;

    // Temporal smoothing of the contact signal.
    private const float SMOOTHING_TIME = 0.06f;

    // Convert the raw contact score into a usable 0-1 curve.
    private const float CONTACT_START = 0.25f;
    private const float CONTACT_FULL = 0.65f;

    // Prevent divisions by extremely tiny values.
    private const float MIN_RANGE = 0.005f;
    private const float MIN_VELOCITY_SCALE = 0.05f;

    // ============================================================
    // Menu
    // ============================================================

    [MenuItem("Tools/Animation/Generate Foot IK Curves")]
    private static void GenerateFootIKCurves()
    {
        Animator sourceAnimator = FindSelectedAnimator();

        if (sourceAnimator == null)
        {
            Debug.LogError(
                "Foot IK Curve Generator: Select the character GameObject " +
                "with its Animator AND the AnimationClip assets to process."
            );

            return;
        }

        if (sourceAnimator.runtimeAnimatorController == null)
        {
            Debug.LogError(
                "Foot IK Curve Generator: The selected Animator has no " +
                "RuntimeAnimatorController."
            );

            return;
        }

        List<AnimationClip> clips = FindSelectedAnimationClips();

        if (clips.Count == 0)
        {
            Debug.LogWarning(
                "Foot IK Curve Generator: No AnimationClips selected."
            );

            return;
        }

        Animator sampleAnimator = null;
        GameObject sampleRoot = null;

        try
        {
            sampleRoot = CreateSamplingInstance(
                sourceAnimator.gameObject
            );

            sampleAnimator = sampleRoot.GetComponent<Animator>();

            if (sampleAnimator == null)
            {
                Debug.LogError(
                    "Foot IK Curve Generator: Sampling instance has no Animator."
                );

                return;
            }

            if (sampleAnimator.avatar == null || !sampleAnimator.isHuman)
            {
                Debug.LogError(
                    "Foot IK Curve Generator: The sampling character must " +
                    "use a valid Humanoid Avatar."
                );

                return;
            }

            AnimationMode.StartAnimationMode();

            int processedCount = 0;

            foreach (AnimationClip clip in clips)
            {
                if (clip == null)
                    continue;

                string assetPath = AssetDatabase.GetAssetPath(clip);

                // We deliberately process extracted .anim files only.
                // Imported FBX sub-assets should be extracted first.
                if (!string.Equals(
                        Path.GetExtension(assetPath),
                        ".anim",
                        StringComparison.OrdinalIgnoreCase))
                {
                    Debug.LogWarning(
                        $"Skipped '{clip.name}'. " +
                        "Extract it as a standalone .anim clip first."
                    );

                    continue;
                }

                if (GenerateCurvesForClip(
                        clip,
                        sampleRoot,
                        sampleAnimator))
                {
                    processedCount++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"Foot IK Curve Generator: Finished. " +
                $"Processed {processedCount}/{clips.Count} clips."
            );
        }
        finally
        {
            if (AnimationMode.InAnimationMode())
            {
                AnimationMode.StopAnimationMode();
            }

            if (sampleRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(sampleRoot);
            }
        }
    }

    [MenuItem("Tools/Animation/Generate Foot IK Curves", true)]
    private static bool ValidateGenerateFootIKCurves()
    {
        return FindSelectedAnimator() != null &&
               FindSelectedAnimationClips().Count > 0;
    }

    // ============================================================
    // Main processing
    // ============================================================

    private static bool GenerateCurvesForClip(
        AnimationClip clip,
        GameObject sampleRoot,
        Animator animator)
    {
        Transform leftFoot =
            animator.GetBoneTransform(HumanBodyBones.LeftFoot);

        Transform rightFoot =
            animator.GetBoneTransform(HumanBodyBones.RightFoot);

        Transform hips =
            animator.GetBoneTransform(HumanBodyBones.Hips);

        if (leftFoot == null ||
            rightFoot == null ||
            hips == null)
        {
            Debug.LogWarning(
                $"Skipped '{clip.name}'. Missing Humanoid foot or hips bone."
            );

            return false;
        }

        int sampleCount = Mathf.Max(
            2,
            Mathf.CeilToInt(clip.length * SAMPLE_RATE) + 1
        );

        float dt = clip.length / (sampleCount - 1);

        float[] times = new float[sampleCount];
        float[] leftY = new float[sampleCount];
        float[] rightY = new float[sampleCount];

        // --------------------------------------------------------
        // Sample animation
        // --------------------------------------------------------

        for (int i = 0; i < sampleCount; i++)
        {
            float time = Mathf.Min(
                i * dt,
                clip.length
            );

            times[i] = time;

            AnimationMode.BeginSampling();

            AnimationMode.SampleAnimationClip(
                sampleRoot,
                clip,
                time
            );

            AnimationMode.EndSampling();

            // IMPORTANT:
            // Use foot Y relative to hips.
            //
            // This removes overall character/root vertical motion.
            leftY[i] = leftFoot.position.y - hips.position.y;
            rightY[i] = rightFoot.position.y - hips.position.y;
        }

        float[] leftCurveValues =
            GenerateContactSignal(leftY, dt);

        float[] rightCurveValues =
            GenerateContactSignal(rightY, dt);

        AnimationCurve leftCurve =
            BuildAnimationCurve(times, leftCurveValues);

        AnimationCurve rightCurve =
            BuildAnimationCurve(times, rightCurveValues);

        // --------------------------------------------------------
        // Write the two curves
        // --------------------------------------------------------

        EditorCurveBinding leftBinding =
            EditorCurveBinding.FloatCurve(
                "",
                typeof(Animator),
                LEFT_CURVE_NAME
            );

        EditorCurveBinding rightBinding =
            EditorCurveBinding.FloatCurve(
                "",
                typeof(Animator),
                RIGHT_CURVE_NAME
            );

        Undo.RecordObject(
            clip,
            "Generate Foot IK Curves"
        );

        AnimationUtility.SetEditorCurves(
            clip,
            new[]
            {
                leftBinding,
                rightBinding
            },
            new[]
            {
                leftCurve,
                rightCurve
            }
        );

        EditorUtility.SetDirty(clip);

        Debug.Log(
            $"Generated Foot IK curves: {clip.name}"
        );

        return true;
    }

    // ============================================================
    // Contact detection
    // ============================================================

    private static float[] GenerateContactSignal(
        float[] footY,
        float dt)
    {
        int count = footY.Length;

        // --------------------------------------------------------
        // 1. Calculate vertical velocity
        // --------------------------------------------------------

        float[] velocity = new float[count];

        for (int i = 0; i < count; i++)
        {
            if (i == 0)
            {
                velocity[i] =
                    (footY[1] - footY[0]) / dt;
            }
            else if (i == count - 1)
            {
                velocity[i] =
                    (footY[i] - footY[i - 1]) / dt;
            }
            else
            {
                velocity[i] =
                    (footY[i + 1] - footY[i - 1]) /
                    (2f * dt);
            }
        }

        float[] absoluteVelocity = new float[count];

        for (int i = 0; i < count; i++)
        {
            absoluteVelocity[i] =
                Mathf.Abs(velocity[i]);
        }

        // --------------------------------------------------------
        // 2. Determine this foot's own Y range
        // --------------------------------------------------------

        float lowY =
            Percentile(
                footY,
                HEIGHT_LOW_PERCENTILE
            );

        float highY =
            Percentile(
                footY,
                HEIGHT_HIGH_PERCENTILE
            );

        float heightRange =
            highY - lowY;

        // --------------------------------------------------------
        // 3. Determine this clip's own velocity range
        // --------------------------------------------------------

        float velocityScale =
            Mathf.Max(
                Percentile(
                    absoluteVelocity,
                    VELOCITY_PERCENTILE
                ),
                MIN_VELOCITY_SCALE
            );

        // --------------------------------------------------------
        // 4. Build raw contact score
        //
        // High score requires:
        //
        //     foot is low
        // AND
        //     foot is moving vertically slowly
        // --------------------------------------------------------

        float[] contact = new float[count];

        for (int i = 0; i < count; i++)
        {
            float heightScore;

            if (heightRange < MIN_RANGE)
            {
                // Essentially no meaningful vertical movement.
                heightScore = 1f;
            }
            else
            {
                float normalizedHeight =
                    Mathf.InverseLerp(
                        lowY,
                        highY,
                        footY[i]
                    );

                heightScore =
                    1f - Mathf.SmoothStep(
                        0f,
                        1f,
                        normalizedHeight
                    );
            }

            float velocityScore =
                1f - Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.Clamp01(
                        absoluteVelocity[i] /
                        velocityScale
                    )
                );

            contact[i] =
                heightScore *
                velocityScore;
        }

        // --------------------------------------------------------
        // 5. Temporal smoothing
        // --------------------------------------------------------

        int smoothingRadius =
            Mathf.Max(
                1,
                Mathf.RoundToInt(
                    SMOOTHING_TIME / dt
                )
            );

        contact =
            MovingAverage(
                contact,
                smoothingRadius
            );

        // --------------------------------------------------------
        // 6. Convert score into actual IK weight
        // --------------------------------------------------------

        for (int i = 0; i < count; i++)
        {
            contact[i] =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(
                        CONTACT_START,
                        CONTACT_FULL,
                        contact[i]
                    )
                );
        }

        return contact;
    }

    // ============================================================
    // Curve construction
    // ============================================================

    private static AnimationCurve BuildAnimationCurve(
        float[] times,
        float[] values)
    {
        Keyframe[] keys =
            new Keyframe[times.Length];

        for (int i = 0; i < keys.Length; i++)
        {
            keys[i] = new Keyframe(
                times[i],
                Mathf.Clamp01(values[i])
            );
        }

        AnimationCurve curve =
            new AnimationCurve(keys);

        for (int i = 0; i < curve.length; i++)
        {
            curve.SmoothTangents(i, 0f);
        }

        curve.preWrapMode = WrapMode.Clamp;
        curve.postWrapMode = WrapMode.Clamp;

        return curve;
    }

    // ============================================================
    // Utility
    // ============================================================

    private static float[] MovingAverage(
        float[] values,
        int radius)
    {
        int count = values.Length;
        float[] result = new float[count];

        for (int i = 0; i < count; i++)
        {
            int start =
                Mathf.Max(0, i - radius);

            int end =
                Mathf.Min(count - 1, i + radius);

            float sum = 0f;
            int samples = 0;

            for (int j = start; j <= end; j++)
            {
                sum += values[j];
                samples++;
            }

            result[i] =
                sum / samples;
        }

        return result;
    }

    private static float Percentile(
        float[] values,
        float percentile)
    {
        float[] sorted =
            (float[])values.Clone();

        Array.Sort(sorted);

        if (sorted.Length == 0)
            return 0f;

        float position =
            Mathf.Clamp01(percentile / 100f) *
            (sorted.Length - 1);

        int lower =
            Mathf.FloorToInt(position);

        int upper =
            Mathf.CeilToInt(position);

        float t =
            position - lower;

        return Mathf.Lerp(
            sorted[lower],
            sorted[upper],
            t
        );
    }

    // ============================================================
    // Selection / sampling setup
    // ============================================================

    private static Animator FindSelectedAnimator()
    {
        foreach (UnityEngine.Object obj in Selection.objects)
        {
            if (obj is GameObject go)
            {
                Animator animator =
                    go.GetComponentInChildren<Animator>();

                if (animator != null)
                    return animator;
            }
        }

        return null;
    }

    private static List<AnimationClip>
        FindSelectedAnimationClips()
    {
        List<AnimationClip> clips =
            new List<AnimationClip>();

        foreach (UnityEngine.Object obj in Selection.objects)
        {
            if (obj is AnimationClip clip)
            {
                if (!clips.Contains(clip))
                    clips.Add(clip);
            }
        }

        return clips;
    }

    private static GameObject CreateSamplingInstance(
        GameObject source)
    {
        GameObject instance =
            UnityEngine.Object.Instantiate(source);

        instance.name =
            "__FootIKCurveSamplingInstance";

        instance.hideFlags =
            HideFlags.HideAndDontSave;

        Animator[] animators =
            instance.GetComponentsInChildren<Animator>(
                true
            );

        foreach (Animator animator in animators)
        {
            animator.enabled = false;
        }

        return instance;
    }
}

#endif