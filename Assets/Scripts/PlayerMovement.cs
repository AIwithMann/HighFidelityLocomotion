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
    [SerializeField] private PlayerBodyIK _bodyIK; // Reference to body IK for jump spring system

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
    #endregion

    #region Public Properties
    public Vector3 Velocity { get; private set; }
    public bool IsSkidding => _isSkiding;
    #endregion

    #region Unity Lifecycle
    private void Start()
    {
        if (_animator == null) _animator = GetComponent<Animator>();
        if (_bodyIK == null) _bodyIK = GetComponent<PlayerBodyIK>();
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
            // Disable root motion for jump states, enable for grounded states
            _animator.applyRootMotion = !IsJumpState(state);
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

            if (jumpRequested)
            {
                _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
                // Apply launch impulse to body IK spring system
                if (_bodyIK != null)
                {
                    _bodyIK.ApplyLaunchImpulse(_verticalVelocity);
                }
            }
        }
        else
        {
            //For the sake of designer maintainability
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
            float v = - _verticalVelocity;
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
        // 1. DAMPEN ANIMATOR PARAMETERS FIRST
        // Calculate the raw move magnitude vector to drive the 2D Blend Tree parameter
        float inputMagnitude = moveDirection.magnitude;

        // 2. RUN Fall VS GROUND EVALUATION
        Vector3 finalMovementDisplacement = Vector3.zero;

        if (state == PlayerState.Fall || state == PlayerState.Launch || state == PlayerState.Impact)
        {
            // Physics-driven movement for jump states (root motion disabled)
            Vector3 airMovement = moveDirection * (_moveSpeed * Fall_SPEED_MULTIPLIER);
            Velocity = airMovement + Vector3.up * _verticalVelocity;
            finalMovementDisplacement = Velocity * Time.deltaTime;
        }
        else
        {
            Vector3 targetVelocity = moveDirection * _moveSpeed;
            float speedChangeRate;

            // Check skidding
            if (moveDirection.magnitude > 0.1f && Velocity.magnitude > 0.1f)
            {
                float directionalAgreement = Vector3.Dot(Velocity.normalized, moveDirection);
                if (directionalAgreement < -0.6f && Velocity.magnitude > 2.0f)
                {
                    _isSkiding = _animator.GetFloat("Speed") > 1.5f;
                }
            }

            speedChangeRate = moveDirection.magnitude > 0 ? _acceleration : _deceleration;

            if (_isSkiding)
            {
                speedChangeRate = _deceleration * 3.0f;
                targetVelocity = Vector3.zero;
                if (Velocity.sqrMagnitude < 0.1f)
                {
                    _isSkiding = false;
                }
            }

            //Velocity = Vector3.MoveTowards(Velocity, targetVelocity, speedChangeRate * Time.deltaTime);

            // GROUNDED LOCOMOTION: consume the single displacement accumulated this frame
            // by OnAnimatorMove. This is the ONLY place root motion becomes velocity.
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
        //Debug.Log(finalMovementDisplacement);

        // Reset storage buffer frame step
        _rootMotionDisplacement = Vector3.zero;
    }

    /// <summary>
    /// Captures root motion translation from the animator. Only ACCUMULATES into
    /// _rootMotionDisplacement -- does NOT move the CharacterController itself.
    /// Movement is applied exactly once, later, in HandleMovement.
    ///
    /// X and Z are swapped to account for the 90° orientation offset in GASP animations
    /// (orientationOffsetY: 90 in import settings), which causes the animation's forward
    /// to be aligned with Unity's +X axis instead of +Z.
    /// </summary>
    private void OnAnimatorMove()
    {
        if (_animator == null || _characterController == null) return;

        // Only apply root motion for grounded states (not for jump states)
        if (!IsJumpState(_currentState))
        {
            Vector3 correctedDelta = new Vector3(-_animator.deltaPosition.x, _animator.deltaPosition.y, -_animator.deltaPosition.z);
            _rootMotionDisplacement += correctedDelta;
        }
        // Jump states: root motion is disabled, so no processing needed
    }
    #endregion
    #endregion
}