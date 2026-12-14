using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    #region Constants
    private const float RESPAWN_HEIGHT = 2f;
    private const float RESPAWN_X = 30f;
    private const float RESPAWN_Z = 30f;
    private const float FALL_TIMEOUT = 3f;
    private const float GROUNDED_VELOCITY = -2f;
    private const float GROUND_CHECK_MAX_DISTANCE = 50f;
    private const float Fall_SPEED_MULTIPLIER = 0.4f;
    #endregion

    #region Serialized Fields
    [SerializeField] private float _moveSpeed = 1f;
    [SerializeField] private float _acceleration = 1f;
    [SerializeField] private float _deceleration = 1f;
    [SerializeField] private float _jumpHeight = 2f;
    [SerializeField] private float _gravity = -9.81f;
    [SerializeField] private float _gravityMultiplier = 1.2f;
    [SerializeField] private float _rayCastLength = 1.5f;
    [SerializeField] private CharacterController _characterController;
    [SerializeField] private Transform _groundCheck;
    [SerializeField] private float _groundDistance;
    [SerializeField] private Animator _animator; // Cached animator to evaluate Root Motion properties

    [Header("Impact Transition")]
    [SerializeField] private float _impactTransitoinDuration = 1f;
    [SerializeField] private float _impactPredictionBuffer = 0.1f;
    [SerializeField] private float _maxFallPredictionDistance = 50f;
    #endregion

    #region Private Fields
    private LayerMask _groundMask;
    private float _timeNotGrounded;
    private float _verticalVelocity;
    private PlayerState _currentState;
    private bool _isSkiding;

    // Accumulates ONE frame's worth of (axis-corrected) displacement, written only in
    // OnAnimatorMove and consumed/cleared exactly once per frame in HandleMovement.
    private Vector3 _rootMotionDisplacement = Vector3.zero;

    private float _previousCorrectedBodyY;
    private float _animationDeltaY;
    private bool _jumpBodyInitialized;
    #endregion

    #region Public Properties
    public Vector3 Velocity { get; private set; }
    public bool IsSkidding => _isSkiding;
    #endregion

    #region Unity Lifecycle
    private void Start()
    {
        if (_animator == null) _animator = GetComponent<Animator>();
        // Ensure root motion is enabled by default for grounded states
        _animator.applyRootMotion = true;
    }
    #endregion

    #region Public Methods
    public bool IsGrounded()
    {
        return Physics.CheckSphere(_groundCheck.position, _groundDistance, _groundMask);
    }

    public bool HasImpactTimeLeft()
    {
        float leftFootTimeToImpact = CalculateTimeToImpact(HumanBodyBones.LeftFoot);
        float rightFootTimeToImpact = CalculateTimeToImpact(HumanBodyBones.RightFoot);
        
        float maxTimeToImpact = Mathf.Max(leftFootTimeToImpact, rightFootTimeToImpact);

        return maxTimeToImpact <= (_impactTransitoinDuration + _impactPredictionBuffer);
    }


    public void SetGroundMask(LayerMask groundMask)
    {
        _groundMask = groundMask;
    }

    public float DistanceToGround()
    {
        if (Physics.Raycast(_groundCheck.position, Vector3.down, out RaycastHit hit, GROUND_CHECK_MAX_DISTANCE, _groundMask))
        {
            return hit.distance;
        }
        return float.MaxValue;
    }

    public void HandleMovement(PlayerState state, bool jumpRequested, Vector3 moveDirection)
    {
        // Detect state changes for root motion control
        if (_currentState != state)
        {
            _currentState = state;
        }

        HandleGravity(jumpRequested);
        HandleMovementActual(moveDirection, state);
    }

    private bool IsJumpState(PlayerState state)
    {
        return state == PlayerState.Launch || state == PlayerState.Fall || state == PlayerState.Impact;
    }
    #endregion

    #region Private Methods
    private Vector3 AdjustVelocityToSlope(Vector3 velocity)
    {
        if (Physics.Raycast(_groundCheck.position + Vector3.up, Vector3.down, out RaycastHit hit, _rayCastLength, _groundMask))
        {
            if (hit.normal != Vector3.up)
            {
                return Vector3.ProjectOnPlane(velocity, hit.normal);
            }
        }
        return velocity;
    }

    #region Level 1
    private void HandleGravity(bool jumpRequested)
    {
        if (IsGrounded() && _verticalVelocity < 0)
        {
            _timeNotGrounded = 0f;
            _verticalVelocity = GROUNDED_VELOCITY;
        }
        else
        {
            _timeNotGrounded += Time.deltaTime;
            if (_timeNotGrounded > FALL_TIMEOUT)
            {
                RespawnPlayer();
            }
            else
            {
                _verticalVelocity += _gravityMultiplier * _gravity * Time.deltaTime;
            }
        }
    }
    

    private void RespawnPlayer()
    {
        _characterController.enabled = false;
        transform.position = new Vector3(RESPAWN_X, RESPAWN_HEIGHT, RESPAWN_Z);
        Velocity = Vector3.zero;
        _timeNotGrounded = 0f;
        _characterController.enabled = true;
        _rootMotionDisplacement = Vector3.zero;
        _animator.applyRootMotion = true; // Reset root motion after respawn
    }

    private float CalculateTimeToImpact(HumanBodyBones bone)
    {
        Transform footBone = _animator.GetBoneTransform(bone);
        Vector3 footPosition = footBone.position;

        if (Physics.Raycast(footPosition + Vector3.up, Vector3.down, out RaycastHit hit, _maxFallPredictionDistance, _groundMask))
        {
            float h = footPosition.y - hit.point.y;

            // Use animation-derived vertical velocity during jumps, physics velocity when grounded
            float v;
            if (IsJumpState(_currentState))
            {
                v = -Velocity.y;
            }
            else
            {
                v = -_verticalVelocity;
            }

            float g = -_gravity * _gravityMultiplier;

            float d = v * v + 2f * g * h;
            if (d >= 0f)
            {
                return (-v + Mathf.Sqrt(d)) / g;
            }
        }
        return float.MaxValue;
    }

    #endregion

    #region Level 2
    private void HandleMovementActual(Vector3 moveDirection, PlayerState state)
    {
        float inputMagnitude = moveDirection.magnitude;

        Vector3 finalMovementDisplacement = Vector3.zero;

        if (state == PlayerState.Fall || state == PlayerState.Launch || state == PlayerState.Impact)
        {
            finalMovementDisplacement = _rootMotionDisplacement;

            float animationVerticalVelocity = _animationDeltaY;
            Vector3 animationHorizontalVelocity = (finalMovementDisplacement - Vector3.up * _animationDeltaY);
            Velocity = animationHorizontalVelocity + Vector3.up * animationVerticalVelocity;
        }
        else
        {
            Vector3 targetVelocity = moveDirection * _moveSpeed;
            float speedChangeRate;

            Vector3 rootMotionVelocity = Time.deltaTime > 0f
                ? _rootMotionDisplacement / Time.deltaTime
                : Vector3.zero;

            if (IsGrounded())
            {
                rootMotionVelocity = AdjustVelocityToSlope(rootMotionVelocity);
            }

            Velocity = rootMotionVelocity + Vector3.up * _verticalVelocity;
            finalMovementDisplacement = Velocity * Time.deltaTime;
        }

        // Apply processing step to character physics container ONCE per frame
        _characterController.Move(finalMovementDisplacement);

        // Reset storage buffer frame step
        _rootMotionDisplacement = Vector3.zero;
    }

    private void OnAnimatorMove()
    {
        if (_animator == null || _characterController == null) return;

        // For jump states, consume full root motion including Y axis
        if (IsJumpState(_currentState))
        {
            // Track body position Y delta for Velocity calculation
            float currentBodyY = _animator.bodyPosition.y;
            if(!_jumpBodyInitialized)
            {
                _previousCorrectedBodyY = currentBodyY;
                _jumpBodyInitialized = true;
                _animationDeltaY = 0f;
            }
            else
            {
                _animationDeltaY = currentBodyY - _previousCorrectedBodyY;
                _previousCorrectedBodyY = currentBodyY;
            }

            // Consume full root motion with axis correction for jump states
            Vector3 correctedDelta = new Vector3(-_animator.deltaPosition.x, _animator.deltaPosition.y, -_animator.deltaPosition.z);
            _rootMotionDisplacement += correctedDelta;
        }
        else
        {
            _jumpBodyInitialized = false;
            // Grounded states: consume root motion normally
            Vector3 correctedDelta = new Vector3(-_animator.deltaPosition.x, _animator.deltaPosition.y, -_animator.deltaPosition.z);
            _rootMotionDisplacement += correctedDelta;
        }
    }
    #endregion
    #endregion
}