using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    #region Constants
    private const int AIR_STATE_GROUNDED = 0;
    private const int AIR_STATE_Launch = 1;
    private const int AIR_STATE_FALLING = 2;
    #endregion

    #region Serialized Fields
    [SerializeField] private Animator _animator;
    [SerializeField] private FootContact _footContact;
    [SerializeField] private float _distanceThresholdForJumpLandingAnimation = 2.0f;
    [SerializeField] private float _interpolationTime = 0.1f;

    [Header("Foot Tracking Settings")]
    [SerializeField] private LayerMask _groundMask;
    [SerializeField] private float _switchThreshold = 0.05f;
    [SerializeField] private float _raycastDistance = 2f;

    [SerializeField] private Transform _leftFootBone;
    [SerializeField] private Transform _rightFootBone;

    [Header("Stop & Phase Settings")]
    [Tooltip("Target Animator state layer for locomotion loops (usually 0).")]
    [SerializeField] private int _locomotionLayerIndex = 0;
    [SerializeField] private float _contactThreshold = 0.2f;
    [SerializeField] private int _directionCommitFrames = 5; // ~80ms at 60fps - tune if needed
    
    #endregion

    #region Private Fields
    private int _airState;
    private bool _leadFootIsLeft = true;

    private float _lastMoveX = 0f;
    private float _lastMoveZ = 0f;

    // Animator Parameter Hashes
    private int _stopRequestedHash;
    private int _phaseTimeHash;
    private int _isSkiddingHash;
    private int _airStateHash;
    private int _gaitHash;
    private int _gaitFloatHash;
    private int _speedHash;
    private int _moveXHash;
    private int _moveZHash;
    private int _leadFootHash;

    private bool _wasStopRequestedLastFrame = false;
    private Vector2 _pendingDirection;
    private int _pendingFrames;
 
    
    // private Transform _leftFootBone;
    // private Transform _rightFootBone;
    #endregion

    #region Static Data
    private static readonly Vector2[] _eightDirections = new Vector2[]
    {
        new Vector2(0, 1),                          // F
        new Vector2(0.7071f, 0.7071f),               // FR
        new Vector2(1, 0),                          // R
        new Vector2(0.7071f, -0.7071f),              // BR
        new Vector2(0, -1),                         // B
        new Vector2(-0.7071f, -0.7071f),             // BL
        new Vector2(-1, 0),                         // L
        new Vector2(-0.7071f, 0.7071f)               // FL
    };

    #endregion

    #region Unity Callbacks
    private void Awake()
    {
        // Cache Parameter Hashes for optimal performance
        _stopRequestedHash = Animator.StringToHash("StopRequested");
        _gaitHash = Animator.StringToHash("Gait");
        _gaitFloatHash = Animator.StringToHash("GaitFloat");
        _speedHash = Animator.StringToHash("Speed");
        _moveXHash = Animator.StringToHash("MoveX");
        _moveZHash = Animator.StringToHash("MoveZ");
        _airStateHash = Animator.StringToHash("AirState");
    }

    private void Start()
    {
        _leftFootBone = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        _rightFootBone = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
    }

    private void OnDrawGizmos()
    {
        if (_rightFootBone != null && _leftFootBone != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(_rightFootBone.position, _leftFootBone.position);
        }
        
    }
    #endregion

    #region Public Methods
    public void HandleAnimation(
        PlayerState state,
        Vector3 velocity,
        float distanceToGround,
        Vector2 moveInput
        )
    {
        UpdateAirState(state, velocity, distanceToGround);
        UpdateGaitParameter(state);
        UpdateSpeedParameter(moveInput);
        UpdateStopState(moveInput, state);
        UpdateStopTrigger(moveInput);
        UpdateDirectionalInput(moveInput);
    }

    // public void OnLoopPhaseWindow(int phaseIndex)
    // {
    //     if (!_animator.GetBool(_stopRequestedHash)) return;

    //     if (phaseIndex == 0) { _animator.SetTrigger("RCP"); }
    //     else if (phaseIndex == 1) { _animator.SetTrigger("LCP"); }

    //     _animator.SetBool(_stopRequestedHash, false);
    // }
    #endregion

    #region Private Methods

    

    /// <summary>
    /// Sets StopRequested when movement input ceases and resets it when grounded/idle.
    /// </summary>
    private void UpdateStopState(Vector2 moveInput, PlayerState state)
    {
        bool hasInput = moveInput.sqrMagnitude > 0.01f;

        if (!hasInput )
        {
            // Player let go of input while moving -> Request Phase-Gated Stop
            _animator.SetBool(_stopRequestedHash, true);
        }
        else if (hasInput || state == PlayerState.Standing)
        {
            // Reset StopRequested as soon as input resumes or character reaches standing state
            _animator.SetBool(_stopRequestedHash, false);
        }
    }

    private void UpdateStopTrigger(Vector2 moveInput)
    {
        if(!_animator.GetBool(_stopRequestedHash))
        {
            _animator.SetBool("LCP", false);
            _animator.SetBool("RCP", false);
            //return;
        }

        float contactL = _animator.GetFloat("Contact_L");
        float contactR = _animator.GetFloat("Contact_R");

        if (contactL > contactR && contactL > _contactThreshold)
        {
            _animator.SetBool("LCP", true);
            _animator.SetBool("RCP", false);
            Debug.Log($"LCP fired at contactL={contactL}, contactR={contactR}");
        }
        else if (contactR > contactL && contactR > _contactThreshold)
        {
            _animator.SetBool("RCP", true);
            _animator.SetBool("LCP", false);
            Debug.Log($"RCP fired at contactL={contactL}, contactR={contactR}");
        }
    }

    private float getFootGroundDistance(Transform footBone)
    {
        Vector3 origin = footBone.position + Vector3.up;
        if(Physics.Raycast(origin, Vector3.down, out RaycastHit hit, _raycastDistance, _groundMask))
        {
            return footBone.position.y - hit.point.y;
        }
        return float.MaxValue;
    }

    private void UpdateAirState(PlayerState state, Vector3 velocity, float distanceToGround)
    {
        if (state == PlayerState.Launch)
        {
            _airState = AIR_STATE_Launch;
        }
        else if (state == PlayerState.Fall)
        {
            _airState = DetermineFallState(velocity, distanceToGround);
        }
        else
        {
            _airState = AIR_STATE_GROUNDED;
        }

        _animator.SetInteger(_airStateHash, _airState);
    }

    private int DetermineFallState(Vector3 velocity, float distanceToGround)
    {
        if (velocity.y < 0f)
        {
            return distanceToGround > _distanceThresholdForJumpLandingAnimation ? AIR_STATE_FALLING : AIR_STATE_GROUNDED;
        }
        return AIR_STATE_Launch;
    }

    private void UpdateGaitParameter(PlayerState state)
    {
        float GaitFloat = 0f;
        int gait = state switch
        {
            PlayerState.Standing => 0,
            PlayerState.Crouching => 1,
            PlayerState.Walking => 2,
            PlayerState.Running => 3,
            PlayerState.Sprinting => 4,
            PlayerState.Launch => 5,
            PlayerState.Fall => 6,
            PlayerState.Impact => 7,
            _ => 0
        };

        if(state == PlayerState.Standing) GaitFloat = 0f;
        else if(state == PlayerState.Walking) GaitFloat = 1f;
        else if(state == PlayerState.Running) GaitFloat = 2f;

        _animator.SetInteger(_gaitHash, gait);
        //Debug.Log(gait);
    }

    private void UpdateSpeedParameter(Vector2 moveInput)
    {
        if (_animator.GetBool(_stopRequestedHash)) return;
        float targetSpeedParameter = Mathf.Clamp01(moveInput.magnitude);
        _animator.SetFloat(_speedHash, targetSpeedParameter, _interpolationTime , Time.deltaTime);
    }

    private void UpdateDirectionalInput(Vector2 moveInput)
    {
        bool stopRequested = _animator.GetBool(_stopRequestedHash);

        if (!stopRequested)
        {
            if (moveInput.magnitude > 0.1f)
            {
                // Only commit a new direction after it's held stable for several
                // consecutive frames - filters out the transient single-key window
                // that happens during asynchronous multi-key release.
                if (Vector2.Angle(moveInput, _pendingDirection) < 10f)
                {
                    _pendingFrames++;
                }
                else
                {
                    _pendingDirection = moveInput;
                    _pendingFrames = 1;
                }
                Debug.Log($"Pending frames: {_pendingFrames}");
                if (_pendingFrames >= _directionCommitFrames)
                {
                    _pendingFrames = 0;
                    _lastMoveX = moveInput.x;
                    _lastMoveZ = moveInput.y;
                }
            }
            _animator.SetFloat(_moveXHash, _lastMoveX, _interpolationTime * 10, Time.deltaTime);
            _animator.SetFloat(_moveZHash, _lastMoveZ, _interpolationTime * 10, Time.deltaTime);
        }
        else
        {
            if (!_wasStopRequestedLastFrame)
            {
                Vector2 snapped = SnapToNearestDirection(new Vector2(_lastMoveX, _lastMoveZ).normalized);
                _lastMoveX = snapped.x;
                _lastMoveZ = snapped.y;
            }
            _animator.SetFloat(_moveXHash, _lastMoveX);
            _animator.SetFloat(_moveZHash, _lastMoveZ);
        }

        _wasStopRequestedLastFrame = stopRequested;
    }

    private Vector2 SnapToNearestDirection(Vector2 normalizedInput)
    {
        // Find the direction with the highest dot product
        float maxDot = -1f;
        Vector2 bestDirection = _eightDirections[0];

        foreach (Vector2 dir in _eightDirections)
        {
            float dot = Vector2.Dot(normalizedInput, dir);
            if (dot > maxDot)
            {
                maxDot = dot;
                bestDirection = dir;
            }
        }

        return bestDirection;
    }
    #endregion
}


