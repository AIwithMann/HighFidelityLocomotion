using UnityEngine;

public class PlayerFootIK : MonoBehaviour
{
    #region Constants
    private const int IK_ACTIVATION_FRAME_THRESHOLD = 10;
    private const float FOOT_RAYCAST_OFFSET = 1.0f;
    #endregion

    #region Serialized Fields
    [Header("References")]
    [SerializeField] private Animator _animator;

    [Header("Layer Setup")]
    [SerializeField] private LayerMask _groundMask;

    [Header("IK Weights & Offsets")]
    [Range(0f, 1f)] [SerializeField] private float _maxFootIKWeight = 1f;
    [Range(0f, 1f)] [SerializeField] private float _minFootIKWeight = 0.2f;
    [Range(0f, 1f)] [SerializeField] private float _upperBound = 0.5f;

    [SerializeField] private float _groundCorrectionBlend = 1f;
    
    [SerializeField] private float _footOffsetIdle = 0.1f; // Foot offset when idle/standing
    [SerializeField] private float _footOffsetMoving = 0.16f; // Foot offset when moving
    [SerializeField] private float _rayCastLengthPelvis = 1.5f;
    [SerializeField] private float _speedThresholdForFullSwing = 0.5f;
    [SerializeField] private float _weightSmoothingSpeed = 12f;
    [SerializeField] private float _footOffsetBlendSpeed = 5f; // How fast to blend between offsets
    [SerializeField] private float _targetImpactLeftWeight = 0.8f;
    [SerializeField] private float _targetImpactRightWeight = 0.8f;

    [SerializeField] private float _stateGateSmoothingSpeed = 12f;
    

    [Header("Pelvis Pull Down")]
    [SerializeField] private float _pelvisPullDownThreshold = 0.3f; // Reduced for more aggressive pull-down on slopes
    [SerializeField] private float _pelvisPullDownSpeed = 8f; // Increased for faster response
    
    [Header("Smoothing Speeds")]
    [SerializeField] private float _footRotationSpeed = 15f;
    #endregion

    #region Private Fields
    public float _lastPelvisOffset;
    private float _currentStateGate; // 0-1 gate for whether IK should be active in this PlayerState at all
    private int _ikActivationFrameCounter;
    
    private Quaternion _currentLeftFootRot = Quaternion.identity;
    private Quaternion _currentRightFootRot = Quaternion.identity;
    private PlayerState _playerState;

    private Vector3 _lastLeftFootPos = Vector3.zero;
    private Vector3 _lastRightFootPos = Vector3.zero;
    private Vector3 _lastCharacterPos = Vector3.zero;
    private float _currentLeftIKWeight = 0f;
    private float _currentRightIKWeight = 0f;

    private Vector3 _leftFootPos = Vector3.zero;
    private Vector3 _rightFootPos = Vector3.zero;

    private float _currentFootOffset = 0.1f; // Dynamic foot offset that blends between idle and moving values
    #endregion

    #region Public Methods
    public void SetGroundMask(LayerMask groundMask) => _groundMask = groundMask;
    public void SetState(PlayerState state) => _playerState = state;
    #endregion

    #region Unity Lifecycle
    private void Start() 
    {
        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }

        if (_groundMask == 0)
        {
            _groundMask = LayerMask.GetMask("Default", "Ground", "Environment");
        }

        _lastLeftFootPos = _animator.GetBoneTransform(HumanBodyBones.LeftFoot).position;
        _lastRightFootPos = _animator.GetBoneTransform(HumanBodyBones.RightFoot).position;
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (_animator == null) return;
        Vector3 bodyRotation = _animator.bodyRotation.eulerAngles;
        _animator.bodyRotation = Quaternion.Euler(bodyRotation.x, bodyRotation.y + 180f, bodyRotation.z);
        UpdateStateGate();
        UpdatePerFootIKWeights();
        UpdateDynamicFootOffset(); // Update foot offset based on movement state

        if (ShouldDisableIK())
        {
            ResetPelvisOffset();
            return;
        }
        if(_playerState == PlayerState.Launch || _playerState == PlayerState.Fall)
        {
            ResetPelvisOffset();
            _animator.bodyPosition = _animator.GetBoneTransform(HumanBodyBones.Hips).position + Vector3.up * -96f;  
            return;
        }

        // Vector3 leftIkPos = _animator.GetIKPosition(AvatarIKGoal.LeftFoot);
        // Vector3 rightIkPos = _animator.GetIKPosition(AvatarIKGoal.RightFoot);
        // _leftFootPos = rightIkPos;
        // _rightFootPos = leftIkPos;

        _leftFootPos = _animator.GetBoneTransform(HumanBodyBones.LeftFoot).position;
        _rightFootPos = _animator.GetBoneTransform(HumanBodyBones.RightFoot).position;
        // Raycast using clean positions
        bool leftHit = Physics.Raycast(_rightFootPos + Vector3.up * FOOT_RAYCAST_OFFSET, Vector3.down, out RaycastHit leftHitInfo, _rayCastLengthPelvis + FOOT_RAYCAST_OFFSET, _groundMask);
        bool rightHit = Physics.Raycast(_leftFootPos + Vector3.up * FOOT_RAYCAST_OFFSET, Vector3.down, out RaycastHit rightHitInfo, _rayCastLengthPelvis + FOOT_RAYCAST_OFFSET, _groundMask);

        // Pull the pelvis down when a foot needs to reach further than the
        // animation's own pose provides (steps down, slopes dropping away).
        // Uses Min of the two feet's needs - the pelvis can only drop as far
        // as the closer/higher foot allows before that leg over-extends.
        if(Vector3.Angle(leftHitInfo.normal, Vector3.up) > 1f || Vector3.Angle(rightHitInfo.normal, Vector3.up) > 1f)
        {
           // Reset pelvis offset without lerping
           _animator.bodyPosition = _animator.GetBoneTransform(HumanBodyBones.Hips).position;
        }
        float pelvisOffset = CalculatePelvisOffset(leftHit, leftHitInfo, rightHit, rightHitInfo);
        //UpdateFootWeightForMoving(leftHitInfo, rightHitInfo);
        ApplyPelvisOffset(pelvisOffset);

        // Re-fetch foot IK targets after the pelvis shift, since bodyPosition
        // changed and the foot goals should be evaluated relative to the new
        // pelvis height before the final raycast-based placement below.
        if (leftHit)
        {
            ProcessFoot(AvatarIKGoal.LeftFoot, leftHitInfo, ref _currentLeftFootRot);
        }
        if (rightHit)
        {
            ProcessFoot(AvatarIKGoal.RightFoot, rightHitInfo, ref _currentRightFootRot);
        }
    }
    #endregion

    #region Private Methods

    /// <summary>
    /// Gates whether Foot IK should be active at all for the current PlayerState
    /// (e.g. off entirely during Jump phases). This is separate from per-foot
    /// swing/plant weighting below - this is a coarse on/off, that is a fine blend.
    /// </summary>
    private void UpdateStateGate()
    {
        float targetGate = CalculateTargetStateGate();
        _currentStateGate = Mathf.Lerp(_currentStateGate, targetGate, Time.deltaTime * _stateGateSmoothingSpeed );
    }

    private float CalculateTargetStateGate()
    {
        if (_playerState == PlayerState.Standing || _playerState == PlayerState.Walking || _playerState == PlayerState.Running)
        {
            _ikActivationFrameCounter++;
            if (_ikActivationFrameCounter >= IK_ACTIVATION_FRAME_THRESHOLD)
            {
                return _maxFootIKWeight;
            }
        }
        else
        {
            _ikActivationFrameCounter = 0;
        }
        return 0f;
    }

    /// <summary>
    /// Per-foot IK weight derived from actual bone velocity, not a pre-authored
    /// curve. Low velocity (foot planted/settling) -> high weight (locked to
    /// ground). High velocity (foot swinging) -> low weight (animation drives
    /// it freely, no ground correction fighting the swing). This works for any
    /// clip - Walk, Run, Crouch, all directions - with no per-clip authoring,
    /// because it measures what the foot is actually doing this frame rather
    /// than replaying an assumption baked in ahead of time.
    /// </summary>
    private void UpdatePerFootIKWeights()
    {
        Transform leftFootBone = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        Transform rightFootBone = _animator.GetBoneTransform(HumanBodyBones.RightFoot);

        Vector3 characterDelta = transform.position - _lastCharacterPos;

        Vector3 leftFootDelta = (leftFootBone.position - _lastLeftFootPos ) - characterDelta;
        Vector3 rightFootDelta = (rightFootBone.position - _lastRightFootPos ) - characterDelta;
        float leftSpeed = leftFootDelta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        float rightSpeed = rightFootDelta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);

        float leftTargetWeight = 1f - Mathf.Clamp01(leftSpeed / _speedThresholdForFullSwing);
        float rightTargetWeight = 1f - Mathf.Clamp01(rightSpeed / _speedThresholdForFullSwing);

        // Smooth to avoid single-frame velocity noise causing weight flicker
        _currentLeftIKWeight = Mathf.Lerp(_currentLeftIKWeight, leftTargetWeight, Time.deltaTime * _weightSmoothingSpeed);
        _currentRightIKWeight = Mathf.Lerp(_currentRightIKWeight, rightTargetWeight, Time.deltaTime * _weightSmoothingSpeed);

        // Final weight = per-foot swing/plant weight, gated by whether IK should
        // be active at all in the current PlayerState.
        float finalLeftWeight = _currentLeftIKWeight * _currentStateGate;
        float finalRightWeight = _currentRightIKWeight * _currentStateGate;
        // if(_playerState == PlayerState.Impact)
        // {
        //     finalLeftWeight = _targetImpactLeftWeight;
        //     finalRightWeight = _targetImpactRightWeight;
        // }

        if(_animator.GetFloat("Speed") > 0.5f)
        {
            finalLeftWeight = Mathf.Clamp(finalLeftWeight, 0f, _upperBound);
            finalRightWeight = Mathf.Clamp(finalRightWeight, 0f,_upperBound);
        }

        _animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, finalLeftWeight);
        _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, finalLeftWeight);
        _animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, finalRightWeight);
        _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, finalRightWeight);

        if(finalLeftWeight > 0.5f || finalRightWeight > 0.5f)
        {
            Debug.Log($"left : {finalLeftWeight}, right: {finalRightWeight}");
        }
        _lastLeftFootPos = leftFootBone.position;
        _lastRightFootPos = rightFootBone.position;
        _lastCharacterPos = transform.position;
    }

    private bool ShouldDisableIK()
    {
        // return _playerState == PlayerState.Fall || 
        //        _playerState == PlayerState.Launch ||
        //        _playerState == PlayerState.Impact;
        return false;
    }

    private void ResetPelvisOffset()
    {
        _lastPelvisOffset = Mathf.Lerp(_lastPelvisOffset, 0f, Time.deltaTime * _pelvisPullDownSpeed);
        _animator.bodyPosition += Vector3.down * _lastPelvisOffset;
    }

    private float CalculatePelvisOffset(bool leftHit, RaycastHit leftHitInfo, bool rightHit, RaycastHit rightHitInfo)
    {
        float leftReachNeeded = leftHit ? CalculateFootReach(_leftFootPos, leftHitInfo) : 0f;
        float rightReachNeeded = rightHit ? CalculateFootReach(_rightFootPos, rightHitInfo) : 0f;

        // Improved pelvis pull-down logic for slopes and stairs:
        // Use the AVERAGE reach requirement for better slope handling
        // This allows the pelvis to drop more aggressively on uneven terrain
        // while still preventing extreme over-extension
        //float avgDistanceNeeded = (leftReachNeeded + rightReachNeeded) * 0.5f;
        float avgDistanceNeeded = Mathf.Max(leftReachNeeded, rightReachNeeded);

        // Apply a multiplier for more aggressive pull-down on slopes/stairs
        // This helps the feet reach further down on uneven terrain
        float slopeMultiplier = 1.2f; // Increase for more aggressive pull-down
        //float adjustedDistance = avgDistanceNeeded * slopeMultiplier;
        float adjustedDistance = avgDistanceNeeded ;

        // Adjust max pull-down based on current foot offset (higher offset = more room for pull-down)
        float maxPullDown = 0.3f + (_currentFootOffset - _footOffsetIdle) * 0.5f; // Dynamic max pull-down 
        // Remove dynamic maxPUllDown
        maxPullDown = 0.3f;
        float clampedOffset = Mathf.Clamp01(adjustedDistance);

        return Mathf.Lerp(_lastPelvisOffset, adjustedDistance, Time.deltaTime * _pelvisPullDownSpeed);
    }

    private void UpdateFootWeightForMoving(RaycastHit leftHit, RaycastHit rightHit)
    {
        float avgSlope = (Vector3.Angle(leftHit.normal, Vector3.up) + Vector3.Angle(rightHit.normal, Vector3.up)) / 2f;


        if(avgSlope > 1f && _animator.GetFloat("Speed") > 0.1f)
        {
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, _minFootIKWeight);
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, _minFootIKWeight);
            _animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, _minFootIKWeight);
            _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, _minFootIKWeight);
        }

    }

    private float CalculateFootReach(Vector3 footPos, RaycastHit hit)
    {
        // Calculate the vertical distance the foot needs to reach
        float verticalDistance = footPos.y - hit.point.y;

        // Lower threshold for more aggressive slope detection
        if (verticalDistance <= _pelvisPullDownThreshold)
        {
            // Calculate how far the foot needs to reach down
            float reachNeeded = (footPos.y - _currentFootOffset) - hit.point.y;

            // Add extra reach for steep slopes (detected via hit normal)
            // float slopeAngle = Vector3.Angle(hit.normal, Vector3.up);
            // if (slopeAngle > 15f) // If slope is steeper than 15 degrees
            // {
            //     float slopeBonus = Mathf.Lerp(0f, 0.1f, (slopeAngle - 15f) / 30f);
            //     reachNeeded += slopeBonus;
            // }

            return reachNeeded;
        }
        return 0f;
    }

    private void ApplyPelvisOffset(float pelvisOffset)
    {
        _lastPelvisOffset = pelvisOffset;
        _animator.bodyPosition += Vector3.down * _lastPelvisOffset;
    }

    /// <summary>
    /// Dynamically adjusts foot offset based on whether character is moving or idle.
    /// Uses higher offset when moving to prevent ground penetration, lower offset when idle for better ground contact.
    /// </summary>
    private void UpdateDynamicFootOffset()
    {
        // Determine target offset based on player state
        float targetOffset;
        bool isMoving = _playerState == PlayerState.Walking ||
                        _playerState == PlayerState.Running ||
                        _playerState == PlayerState.Crouching;

        if (isMoving)
        {
            targetOffset = _footOffsetMoving;
        }
        else
        {
            targetOffset = _footOffsetIdle;
        }


        // Smoothly blend between current and target offset
        _currentFootOffset = Mathf.Lerp(_currentFootOffset, targetOffset, Time.deltaTime * _footOffsetBlendSpeed);
    }

    private void ProcessFoot(AvatarIKGoal footGoal, RaycastHit hit, ref Quaternion currentStoredRot)
    {
        SetFootPosition(footGoal, hit, footGoal == AvatarIKGoal.LeftFoot);
        // SetKneeHint(footGoal);
        SetFootRotationSmooth(footGoal, hit, ref currentStoredRot);
    }

    private void SetKneeHint(AvatarIKGoal footGoal)
    {
        AvatarIKHint hint = (footGoal == AvatarIKGoal.LeftFoot) ? AvatarIKHint.LeftKnee : AvatarIKHint.RightKnee;
        HumanBodyBones kneeBone = (footGoal == AvatarIKGoal.LeftFoot) ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg;

        // Push the hint forward from the knee's CURRENT ANIMATED position -
        // this tells the solver "bend toward here", using the animation's own
        // natural knee direction as the reference, so the corrected leg still
        // bends the way a real leg would for this pose.
        Vector3 kneePos = _animator.GetBoneTransform(kneeBone).position;
        Vector3 hintPos = kneePos + transform.forward * 0.5f; // push hint in front of the knee

        _animator.SetIKHintPosition(hint, hintPos);
        _animator.SetIKHintPositionWeight(hint, 1f); // match your foot IK weight, or keep this always near 1
    }

    private void SetFootPosition(AvatarIKGoal footGoal, RaycastHit hit, bool isLeftFoot)
    {
        Vector3 groundTarget = hit.point;
        
        HumanBodyBones bone = (footGoal == AvatarIKGoal.LeftFoot) ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot;
        Vector3 animatedTarget = _animator.GetBoneTransform(bone).position;
        
        // Vector3 blendedTarget = Vector3.Lerp(animatedTarget, groundTarget, _groundCorrectionBlend);
        // float blendY = Mathf.Lerp(animatedTarget.y, groundTarget.y, _groundCorrectionBlend);
        // blendedTarget.y = blendY;

        // equation = groundTarget + Vector3.up * offset + Vector3.up * animation.y
        Vector3 finalPosition = groundTarget + Vector3.up * _currentFootOffset + Vector3.up * animatedTarget.y;
        _animator.SetIKPosition(footGoal, finalPosition);
    }

    private void SetFootRotationSmooth(AvatarIKGoal footGoal, RaycastHit hit, ref Quaternion currentStoredRot)
    {
        Quaternion animRot = _animator.GetIKRotation(footGoal);
        Vector3 footForward = animRot * Vector3.back;
        Vector3 projectedForward = Vector3.ProjectOnPlane(footForward, hit.normal);
        
        if (projectedForward != Vector3.zero)
        {
            Quaternion targetSlopeRot = Quaternion.LookRotation(projectedForward, hit.normal);
            currentStoredRot = Quaternion.Slerp(currentStoredRot, targetSlopeRot, Time.deltaTime * _footRotationSpeed);
            _animator.SetIKRotation(footGoal, currentStoredRot);
        }
    }
    #endregion

    #region Debugging
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(_leftFootPos, 0.1f);
        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(_rightFootPos, 0.1f);
    }
    #endregion
}