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
    private const float ROTATION_SMOOTH_SPEED = 15f;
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
    [SerializeField] private float _FallHandshakeDuration = 0.5f;
    [SerializeField] private CharacterController _characterController;
    [SerializeField] private Transform _groundCheck;
    [SerializeField] private float _groundDistance;
    [SerializeField] private Animator _animator; // Cached animator to evaluate Root Motion properties
    #endregion

    #region Private Fields
    private LayerMask _groundMask;
    private float _timeNotGrounded;
    private float _verticalVelocity;
    private float _headAnchorRot;
    private PlayerState _lastState;
    private PlayerState _currentState;
    private bool _isHandshakingFromDecoupledToCoupledRotation;
    private Quaternion _handshakeTargetRotation;
    private float _FallHandshakeTimer = 0f;
    private bool _isSkiding;
    private bool _isWaitingForFallHandshakeDelay = false;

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
        // Ensure root motion is enabled by default for grounded states
        _animator.applyRootMotion = true;
    }
    
    private void OnAnimatorIK(int layerIndex)
    {
        _animator.bodyPosition =  _characterController.transform.position + Vector3.up * 0.96f;
    }
    #endregion

    #region Public Methods
    public bool IsGrounded()
    {
        return Physics.CheckSphere(_groundCheck.position, _groundDistance, _groundMask);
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

    public bool IsHandshakingRotation()
    {
        return _isHandshakingFromDecoupledToCoupledRotation;
    }

    public bool IsWaitingForFallHandshakeDelay()
    {
        return _isWaitingForFallHandshakeDelay;
    }

    public void HandleMovementAndRotation(PlayerState state, bool jumpRequested, bool isUsingFirstPersonCamera, bool cameraChanged, Vector3 moveDirection, Vector3 lookDelta, PlayerCameraController cc)
    {
        if (_animator == null) _animator = GetComponent<Animator>();

        // Detect state changes for root motion control
        if (_currentState != state)
        {
            // Disable root motion for jump states, enable for grounded states
            _animator.applyRootMotion = !IsJumpState(state);
            _currentState = state;
        }

        HandleGravity(jumpRequested);
        HandleMovement(moveDirection, state);
        HandleRotation(isUsingFirstPersonCamera, cameraChanged, cc, state, lookDelta, moveDirection);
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
    #endregion

    #region Level 2
    private void HandleMovement(Vector3 moveDirection, PlayerState state)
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

    #region Level 3
    private void HandleRotation(bool isUsingFirstPersonCamera, bool cameraChanged, PlayerCameraController cc, PlayerState state, Vector3 lookDelta, Vector3 moveDirection)
    {
        if (isUsingFirstPersonCamera)
        {
            HandleFirstPersonRotation(cameraChanged, cc, lookDelta);
        }
        else
        {
            HandleThirdPersonRotation(state, cc, lookDelta, moveDirection);
        }
        _lastState = state;
    }

    private void HandleFirstPersonRotation(bool cameraChanged, PlayerCameraController cc, Vector3 lookDelta)
    {
        if (cameraChanged)
        {
            transform.rotation = Quaternion.Euler(0f, cc.HeadAnchor.eulerAngles.y, 0f);
            cc.HeadAnchor.localRotation = Quaternion.Euler(0f, 0f, 0f);
            cc.ResetLocalYaw();
        }
        else
        {
            transform.Rotate(Vector3.up * lookDelta.x * cc.SensitivityX);
        }
    }

    private void HandleThirdPersonRotation(PlayerState state, PlayerCameraController cc, Vector3 lookDelta, Vector3 moveDirection)
    {
        HandleHandshake(state, cc);

        if (_isHandshakingFromDecoupledToCoupledRotation)
        {
            ExecuteHandshakeRotation(cc);
        }
        else if (state == PlayerState.Walking || state == PlayerState.Running || (state == PlayerState.Crouching && moveDirection.magnitude > 0.1) )
        {
            HandleCoupledRotation(lookDelta, cc);
        }
        Debug.DrawRay(transform.position, transform.forward * 2f, Color.red);
        Debug.DrawRay(cc.HeadAnchor.position, cc.HeadAnchor.forward * 2f, Color.blue);
    }

    private void HandleHandshake(PlayerState state, PlayerCameraController cc)
    {
        if (state == PlayerState.Walking || state == PlayerState.Sprinting)
        {
            if (_lastState == PlayerState.Standing)
            {
                _FallHandshakeTimer = 0f;
                _isHandshakingFromDecoupledToCoupledRotation = true;
            }
            else if (_lastState == PlayerState.Fall && !_isWaitingForFallHandshakeDelay)
            {
                _isWaitingForFallHandshakeDelay = true;
                _FallHandshakeTimer = _FallHandshakeDuration;
            }
        }

        if (_isWaitingForFallHandshakeDelay)
        {
            _FallHandshakeTimer -= Time.deltaTime;
            if (_FallHandshakeTimer <= 0f)
            {
                _FallHandshakeTimer = 0f;
                _isWaitingForFallHandshakeDelay = false;
                _isHandshakingFromDecoupledToCoupledRotation = true;
            }
        }

        if (_isHandshakingFromDecoupledToCoupledRotation)
        {
            _handshakeTargetRotation = Quaternion.Euler(0f, cc.HeadAnchor.eulerAngles.y, 0f);
        }
    }

    private void ExecuteHandshakeRotation(PlayerCameraController cc)
    {
        float rawYawBeforeSlerp = transform.eulerAngles.y;
        transform.rotation = Quaternion.Slerp(transform.rotation, _handshakeTargetRotation, Time.deltaTime * ROTATION_SMOOTH_SPEED);
        float turnedDelta = Mathf.DeltaAngle(rawYawBeforeSlerp, transform.eulerAngles.y);
        cc.UpdateYawDuringHandshake(turnedDelta);

        if (Quaternion.Angle(transform.rotation, _handshakeTargetRotation) < 1f)
        {
            _isHandshakingFromDecoupledToCoupledRotation = false;
        }
    }

    private void HandleCoupledRotation(Vector3 lookDelta, PlayerCameraController cc)
    {
        transform.Rotate(Vector3.up * lookDelta.x * cc.SensitivityX);
    }
    #endregion
    #endregion
}