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
    [SerializeField] private float _footOffset = 0.11f;
    [SerializeField] private float _rayCastLengthPelvis = 1.5f;
    [SerializeField] private float _pelvisPullDownThreshold = 0.5f;
    
    [Header("Smoothing Speeds")]
    [SerializeField] private float _pelvisPullDownSpeed = 6f;
    [SerializeField] private float _footRotationSpeed = 15f;
    #endregion

    #region Private Fields
    private float _lastPelvisOffset;
    private float _currentIKWeight;
    private int _ikActivationFrameCounter;
    
    private Quaternion _currentLeftFootRot = Quaternion.identity;
    private Quaternion _currentRightFootRot = Quaternion.identity;
    private PlayerState _playerState;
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

        // Fallback: If GroundMask wasn't set externally, default to Default/Ground layers
        if (_groundMask == 0)
        {
            _groundMask = LayerMask.GetMask("Default", "Ground", "Environment");
        }
    }

    private void OnAnimatorIK(int layerIndex)
    {
        return;
        if (_animator == null) return;

        UpdateIKWeights();
        
        if (ShouldDisableIK())
        {
            ResetPelvisOffset();
            return;
        }

        Vector3 leftFootPos = _animator.GetIKPosition(AvatarIKGoal.LeftFoot);
        Vector3 rightFootPos = _animator.GetIKPosition(AvatarIKGoal.RightFoot);

        float pelvisOffset = CalculatePelvisOffset(leftFootPos, rightFootPos);
        ApplyPelvisOffset(pelvisOffset);

        leftFootPos += Vector3.down * pelvisOffset;
        rightFootPos += Vector3.down * pelvisOffset;

        ProcessFoot(AvatarIKGoal.LeftFoot, leftFootPos, ref _currentLeftFootRot);
        ProcessFoot(AvatarIKGoal.RightFoot, rightFootPos, ref _currentRightFootRot);
    }
    #endregion

    #region Private Methods
    private void UpdateIKWeights()
    {
        float targetWeight = CalculateTargetIKWeight();
        _currentIKWeight = Mathf.Lerp(_currentIKWeight, targetWeight, Time.deltaTime * 10f);   

        _animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, _currentIKWeight);
        _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, _currentIKWeight);
        _animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, _currentIKWeight);
        _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, _currentIKWeight);
    }

    private float CalculateTargetIKWeight()
    {
        if (_playerState == PlayerState.Standing || _playerState == PlayerState.Walking || _playerState == PlayerState.Sprinting)
        {
            _ikActivationFrameCounter++;
            if (_ikActivationFrameCounter >= IK_ACTIVATION_FRAME_THRESHOLD)
            {
                // FIXED: Multipliers corrected so IK is active during Standing and Walking!
                return 1.0f;
                // return _playerState switch
                // {
                //     PlayerState.Standing => _maxFootIKWeight * 1.0f,
                //     PlayerState.Walking  => _maxFootIKWeight * 0.8f,
                //     PlayerState.Sprinting => _maxFootIKWeight * 0.4f, // Lower weight at high speed to avoid awkward leg stretches
                //     _ => 0f
                // };
            }
        }
        else
        {
            _ikActivationFrameCounter = 0;
        }
        return 0f;
    }

    private bool ShouldDisableIK()
    {
        return _playerState == PlayerState.Airborne || 
               _playerState == PlayerState.Jumping;
    }

    private void ResetPelvisOffset()
    {
        _lastPelvisOffset = Mathf.Lerp(_lastPelvisOffset, 0f, Time.deltaTime * _pelvisPullDownSpeed);
        _animator.bodyPosition += Vector3.down * _lastPelvisOffset;
    }

    private float CalculatePelvisOffset(Vector3 leftFootPos, Vector3 rightFootPos)
    {
        float leftReachNeeded = CalculateFootReach(leftFootPos);
        float rightReachNeeded = CalculateFootReach(rightFootPos);
        float maxDistanceNeeded = Mathf.Max(0f, Mathf.Max(leftReachNeeded, rightReachNeeded));
        
        return Mathf.Lerp(_lastPelvisOffset, maxDistanceNeeded, Time.deltaTime * _pelvisPullDownSpeed);
    }

    private float CalculateFootReach(Vector3 footPos)
    {
        if (Physics.Raycast(footPos + Vector3.up, Vector3.down, out RaycastHit hit, _rayCastLengthPelvis, _groundMask))
        {
            if ((footPos.y - hit.point.y) <= _pelvisPullDownThreshold)
            {
                return (footPos.y - _footOffset) - hit.point.y;
            }
        }
        return 0f;
    }

    private void ApplyPelvisOffset(float pelvisOffset)
    {
        _lastPelvisOffset = pelvisOffset;
        _animator.bodyPosition += Vector3.down * _lastPelvisOffset;
    }

    private void ProcessFoot(AvatarIKGoal footGoal, Vector3 footPos, ref Quaternion currentStoredRot)
    {
        if (Physics.Raycast(footPos + Vector3.up * FOOT_RAYCAST_OFFSET, Vector3.down, out RaycastHit hit, _rayCastLengthPelvis + FOOT_RAYCAST_OFFSET, _groundMask))
        {
            SetFootPosition(footGoal, hit);
            SetFootRotationSmooth(footGoal, hit, ref currentStoredRot);
        }
    }

    private void SetFootPosition(AvatarIKGoal footGoal, RaycastHit hit)
    {
        _animator.SetIKPosition(footGoal, hit.point + Vector3.up * _footOffset);
    }

    private void SetFootRotationSmooth(AvatarIKGoal footGoal, RaycastHit hit, ref Quaternion currentStoredRot)
    {
        Quaternion animRot = _animator.GetIKRotation(footGoal);
        Vector3 footForward = animRot * Vector3.forward;
        Vector3 projectedForward = Vector3.ProjectOnPlane(footForward, hit.normal);
        
        if (projectedForward != Vector3.zero)
        {
            Quaternion targetSlopeRot = Quaternion.LookRotation(projectedForward, hit.normal);
            
            // FIXED: Smoothly interpolate foot rotation toward target ground normal
            currentStoredRot = Quaternion.Slerp(currentStoredRot, targetSlopeRot, Time.deltaTime * _footRotationSpeed);
            _animator.SetIKRotation(footGoal, currentStoredRot);
        }
    }
    #endregion
}