// using UnityEngine;
// using UnityEditor;

// public class FootIkWeightCurves : EditorWindow
// {
//     [MenuItem("Tools/Foot IK Weight Curves")]
//     public static void BakeSelectedClips()
//     {
//         Object[] selectedObjects = Selection.objects;
//         List<AnimationClip> clips = CreateClipArray(selectedObjects);
        
//         // Get curve bindings
//        List<AnimationCurve> curves = CreateCurveArray(clips);

//     }

//     public static List<AnimationClip> CreateClipArray(Object[] objects)
//     {
//         List<AnimationClip> clips = new List<AnimationClip>();
//         foreach(Object obj in objects)
//         {
//             if(obj is AnimationClip clip)
//             {
//                 clips.Add(clip as AnimationClip);
//             }
//         }
//         return clips;
//     }

//     public static List<AnimationCurve> CreateCurveArray(List<AnimationClip> clips)
//     {
//         List<AnimationCurve> curves = new List<AnimationCurve>();
//         foreach(AnimationClip clip in clips)
//         {
//             AnimationClipCurveData[] curveData = AnimationUtility.GetCurveBinding(clip);
//             foreach(var binding in curveData){
//                 {
//                     if(binding.propertyName == "Right Foot T.y")
//                     {
//                         AnimationCurve curve = AnimationUtility.GetEditorCurve(clip, binding);
//                         curves.Add(curve);
//                     }
//                 }
//             }
//         }
//         return curves;
//     }
// }