// using UnityEngine;

// [RequireComponent(typeof(Animator))]
// public class RootBoneYController : MonoBehaviour
// {
//     [SerializeField] private Animator animator;
//     [SerializeField] private CharacterController controller;
    
//     [Header("Root Bone")]
//     [SerializeField] private Transform rootBone; // SKM_Mannequin_ Root_T or Hips
    
//     [Header("Offset")]
//     [Tooltip("Local Y offset of the root bone relative to the GameObject origin at bind pose.")]
//     [SerializeField] private float bindPoseRootOffsetY = 0f;

//     private void Reset()
//     {
//         animator = GetComponent<Animator>();
//         controller = GetComponent<CharacterController>();
//     }

//     private void Start()
//     {
//         if (animator == null) animator = GetComponent<Animator>();
//         if (controller == null) controller = GetComponent<CharacterController>();
//         if (rootBone == null) rootBone = animator.GetBoneTransform(HumanBodyBones.Hips);

//         Debug.Log($"RootBoneYController started. Animator: {animator != null}, RootBone: {rootBone != null}");
//         Debug.Log($"Animator enabled: {animator.enabled}, Controller assigned: {animator.runtimeAnimatorController != null}");
//     }

//     private void Update()
//     {
//         Debug.Log("HI");
//     }

//     /// <summary>
//     /// After Animator evaluates, before IK solves.
//     /// Forces root bone world Y to match GameObject Y + bind pose offset.
//     /// Animation root curves are completely ignored for vertical positioning.
//     /// </summary>
//     private void OnAnimatorIK(int layerIndex)
//     {
//         Debug.Log($"OnAnimatorIK called - Layer: {layerIndex}, RootBone: {rootBone != null}");
//         if (layerIndex != 0) return;
//         if (rootBone == null) return;

//         // GameObject Y is the authority. Add bind pose offset so the skeleton
//         // maintains its natural height relative to the origin.
//         float targetWorldY = transform.position.y + bindPoseRootOffsetY;

//         Vector3 pos = rootBone.position;
//         pos.y = targetWorldY;
//         rootBone.position = pos;
//         Debug.Log($"RootBone position updated to: {rootBone.position}");
//     }
// }