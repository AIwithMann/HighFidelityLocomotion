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
    private const float AIRBORNE_SPEED_MULTIPLIER = 0.4f;
    #endregion

    #region Serialized Fields
    [SerializeField] private float _moveSpeed = 5f; // Kept specifically for airborne fallback speed
    [SerializeField] private float _speedMultiplier = 2f;
    [SerializeField] private float _jumpHeight = 2f;
    [SerializeField] private float _gravity = -9.81f;
    [SerializeField] private float _gravityMultiplier = 1.2f;
    [SerializeField] private float _rayCastLength = 1.5f;
    [SerializeField] private float _airborneHandshakeDuration = 0.5f;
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
    private bool _isHandshakingFromDecoupledToCoupledRotation;
    private Quaternion _handshakeTargetRotation;
    private float _airborneHandshakeTimer = 0f;
    private bool _isWaitingForAirborneHandshakeDelay = false;
    
    // Tracks current processed root motion calculation vectors
    private Vector3 _rootMotionDisplacement = Vector3.zero;
    #endregion

    #region Public Properties
    public Vector3 Velocity { get; private set; }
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
    
    public bool IsWaitingForAirborneHandshakeDelay()
    {
        return _isWaitingForAirborneHandshakeDelay;
    }

    public void HandleMovementAndRotation(PlayerState state, bool jumpRequested, bool isSprinting, bool isUsingFirstPersonCamera, bool cameraChanged, Vector3 moveDirection, Vector3 lookDelta, PlayerCameraController cc)
    {
        if (_animator == null) _animator = GetComponent<Animator>();

        HandleGravity(jumpRequested);
        HandleMovement(moveDirection, isSprinting, state);
        HandleRotation(isUsingFirstPersonCamera, cameraChanged, cc, state, lookDelta);
    }
    #endregion

    #region Private Methods
    private Vector3 AdjustVelocityToSlope(Vector3 velocity)
    {
        if(Physics.Raycast(_groundCheck.position + Vector3.up, Vector3.down, out RaycastHit hit, _rayCastLength, _groundMask))
        {
            if(hit.normal != Vector3.up)
            {
                return Vector3.ProjectOnPlane(velocity, hit.normal);
            }
        }
        return velocity;
    }

    #region Level 1
    private void HandleGravity(bool jumpRequested)
    {
        if(IsGrounded() && _verticalVelocity < 0)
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
            _timeNotGrounded += Time.deltaTime;
            if(_timeNotGrounded > FALL_TIMEOUT)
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
    }
    #endregion

    #region Level 2
    private void HandleMovement(Vector3 moveDirection, bool isSprinting, PlayerState state)
    {
        // 1. DAMPEN ANIMATOR PARAMETERS FIRST
        // Calculate the raw move magnitude vector to drive the 2D Blend Tree parameter
        float inputMagnitude = moveDirection.magnitude;
        float speedParameterValue = isSprinting && inputMagnitude > 0.1f ? inputMagnitude * _speedMultiplier : inputMagnitude;
        
        // Pass normalized blended inputs directly to the engine's animation tree
        

        // 2. RUN AIRBORNE VS GROUND EVALUATION
        Vector3 finalMovementDisplacement = Vector3.zero;

        if (state == PlayerState.Airborne || state == PlayerState.Jumping)
        {
            // Fallback to manual script forces when mid-air since root motion loops are generally grounded
            Vector3 airMovement = moveDirection * (_moveSpeed * AIRBORNE_SPEED_MULTIPLIER);
            Velocity = airMovement + Vector3.up * _verticalVelocity;
            finalMovementDisplacement = Velocity * Time.deltaTime;
        }
        else
        {
            // GROUNDED LOGOCMOTION: Intercept the delta vector extracted by the animator 
            Vector3 rootMotionVelocity = _rootMotionDisplacement / Time.deltaTime;

            if (IsGrounded())
            {
                rootMotionVelocity = AdjustVelocityToSlope(rootMotionVelocity);
            }

            Velocity = rootMotionVelocity + Vector3.up * _verticalVelocity;
            
            // Stitch the custom vertical physics integration with the captured horizontal motion translation
            finalMovementDisplacement = Velocity * Time.deltaTime;
            //finalMovementDisplacement = rootMotionVelocity * Time.deltaTime + Vector3.up * (_verticalVelocity * Time.deltaTime);
        }

        // Apply processing step to character physics container
        _characterController.Move(finalMovementDisplacement);
        
        // Reset storage buffer frame step
        _rootMotionDisplacement = Vector3.zero;
    }

    /// <summary>
    /// Mandatory internal callback function required to trap raw asset-driven translation transformations.
    /// </summary>
    private void OnAnimatorMove()
    {
        if (_animator == null) return;

        // Cache the raw internal motion coordinates tracked by the current active clip state frame
        _rootMotionDisplacement += _animator.deltaPosition;
    }
    #endregion

    #region Level 3
    private void HandleRotation(bool isUsingFirstPersonCamera, bool cameraChanged, PlayerCameraController cc, PlayerState state, Vector3 lookDelta)
    {
        if (isUsingFirstPersonCamera)
        {
            HandleFirstPersonRotation(cameraChanged, cc, lookDelta);
        }
        else
        {
            HandleThirdPersonRotation(state, cc, lookDelta);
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

    private void HandleThirdPersonRotation(PlayerState state, PlayerCameraController cc, Vector3 lookDelta)
    {
        HandleHandshake(state, cc);
        
        if (_isHandshakingFromDecoupledToCoupledRotation)
        {
            ExecuteHandshakeRotation(cc);
        }
        else if (state == PlayerState.Walking || state == PlayerState.Sprinting)
        {
            HandleCoupledRotation(lookDelta, cc);
        }
        Debug.DrawRay(transform.position, transform.forward * 2f, Color.red);
        Debug.DrawRay(cc.HeadAnchor.position, cc.HeadAnchor.forward * 2f, Color.blue);
    }

    private void HandleHandshake(PlayerState state, PlayerCameraController cc)
    {
        if(state == PlayerState.Walking || state == PlayerState.Sprinting)
        { 
            if(_lastState == PlayerState.Standing)
            {
                _airborneHandshakeTimer = 0f;
                _isHandshakingFromDecoupledToCoupledRotation = true;
            }
            else if (_lastState == PlayerState.Airborne && !_isWaitingForAirborneHandshakeDelay)
            {
                _isWaitingForAirborneHandshakeDelay = true;
                _airborneHandshakeTimer = _airborneHandshakeDuration;
            }
        }
        
        if(_isWaitingForAirborneHandshakeDelay)
        {
            _airborneHandshakeTimer -= Time.deltaTime;
            if(_airborneHandshakeTimer <= 0f)
            {
                _airborneHandshakeTimer = 0f;
                _isWaitingForAirborneHandshakeDelay = false;
                _isHandshakingFromDecoupledToCoupledRotation = true;
            }
        }
        
        if(_isHandshakingFromDecoupledToCoupledRotation)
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