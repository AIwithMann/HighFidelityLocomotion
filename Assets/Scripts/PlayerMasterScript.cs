using UnityEngine;
using UnityEngine.InputSystem;

public enum PlayerState
{
    Standing = 0,
    Crouching = 1,
    Walking = 2,
    Running = 3,
    Sprinting = 4,
    Launch = 5,
    Fall = 6,
    Impact = 7
}

public class PlayerMasterScript : MonoBehaviour
{
    [Header("Global Parameters")]
    [SerializeField] private LayerMask _groundMask;
    [SerializeField] private Vector2 _rotation;
    

    [Header("Component References")]
    [SerializeField] private PlayerInputReader _inputReader;
    [SerializeField] private PlayerMovement _movementController;
    [SerializeField] private PlayerRotation _rotationController;
    [SerializeField] private PlayerCameraController _cameraController;
    [SerializeField] private PlayerAnimationController _animationController;
    [SerializeField] private PlayerFootIK _footIK;
    [SerializeField] private PlayerHeadIK _headIK;
    [SerializeField] private PlayerBodyIK _bodyIK;

    [Header("Timing Parameters")]
    [SerializeField] private float _jumpIgnoreGroundDuration = 0.15f;
    [SerializeField] private float _impactIgnoreGroundDuration = 0.5f;

    private PlayerState _currentPlayerState;
    private PlayerState _lastPlayerState;

    private float _jumpStateTimeout = 0f;
    private float _impactStateTimeout = 0f;

    private const float JUMP_IGNORE_GROUND_DURATION = 0.15f; // Safety window to prevent ground check flicker
    private const float IMPACT_IGNORE_GROUD_DURATION = 0.15f;

    private PlayerState _previousPlayerState;
    private int _stateFrameCount = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (_inputReader == null) _inputReader = GetComponent<PlayerInputReader>();
        if (_movementController == null) _movementController = GetComponent<PlayerMovement>();
        if (_rotationController == null) _rotationController = GetComponent<PlayerRotation>();
        if (_cameraController == null) _cameraController = GetComponent<PlayerCameraController>();
        if (_animationController == null) _animationController = GetComponent<PlayerAnimationController>();
        if (_footIK == null) _footIK = GetComponent<PlayerFootIK>();
        if (_headIK == null) _headIK = GetComponent<PlayerHeadIK>();
        if (_bodyIK == null) _bodyIK = GetComponent<PlayerBodyIK>();

        if (_movementController != null) _movementController.SetGroundMask(_groundMask);
        if (_footIK != null) _footIK.SetGroundMask(_groundMask);

        if (_cameraController != null)
        {
            _cameraController.UpdateCameraView(true); // Default to First Person
        }
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        _headIK.SetHeadAnchor(_cameraController.HeadAnchor);
    }

    // Update is called once per frame
    void Update()
    {
        if(Keyboard.current.tKey.isPressed){
            Time.timeScale = Time.timeScale == 1.0f? 0.2f: 1.0f;
        }
        _inputReader.ResetTemporaryStates(_currentPlayerState);
        _inputReader.ReadInput();
        PlayerInputReader.PlayerInputData inputData = _inputReader.GetInputData();
        ChangeState(inputData.gaitState, inputData.jumpRequested,  inputData.moveInput);
        if (_currentPlayerState == _previousPlayerState)
        {
            // Increment frame count if the state is the same
            _stateFrameCount++;
        }
        else
        {
            // Don't log a zero-count on the very first frame of the game
            if (_stateFrameCount > 0)
            {
                Debug.Log($"<color=cyan>{_previousPlayerState}</color> x{_stateFrameCount}");
            }

            // Reset tracking for the new state
            _previousPlayerState = _currentPlayerState;
            _stateFrameCount = 1; // Count this initial frame
        }
        // 1. Movement (gravity, root motion, position)
        _movementController.HandleMovement(_currentPlayerState, inputData.jumpRequested, inputData.moveDirection);

        // 2. Rotation (camera coupling, handshake)
        _rotationController.HandleRotation(
            inputData.isUsingFirstPersonCamera,
            inputData.shouldChangeCamera,
            _cameraController,
            _currentPlayerState,
            inputData.lookDelta,
            inputData.moveDirection
        );

        // 3. Camera (uses rotation state)
        _cameraController.HandleRotationAndFOV(
            _currentPlayerState,
            inputData.lookDelta,
            inputData.isUsingFirstPersonCamera,
            inputData.gaitState,
            inputData.moveDirection,
            _rotationController.IsHandshakingRotation(),
            _rotationController.IsWaitingForFallHandshakeDelay()
        );

        // 4. IK systems (automatic execution order via Unity)
        _footIK.SetState(_currentPlayerState);
        _headIK.SetState(_currentPlayerState);
        _bodyIK.SetState(_currentPlayerState);
        
        // Only update camera priority when mode changes
        if (inputData.shouldChangeCamera)
            _cameraController.UpdateCameraView(inputData.isUsingFirstPersonCamera);

        _animationController.HandleAnimation(_currentPlayerState, _movementController.Velocity, _movementController.DistanceToGround(), inputData.moveInput);
    }
    
    /// <summary>
    /// Updates player state based on input, grounded status, and jump initiation.
    /// </summary>
    private void ChangeState(PlayerInputReader.GaitState gaitState, bool jumpRequested,  Vector2 moveInput)
    {
        // Tick down our safety timers
        if (_jumpStateTimeout > 0f)
        {
            _jumpStateTimeout -= Time.deltaTime;
        }

        if (_impactStateTimeout > 0f)
        {
            _impactStateTimeout -= Time.deltaTime;
        }

        // 1. Trigger Jump Phase
        if (jumpRequested && _currentPlayerState != PlayerState.Fall && _currentPlayerState != PlayerState.Launch)
        {
            _currentPlayerState = PlayerState.Launch;
            _jumpStateTimeout = JUMP_IGNORE_GROUND_DURATION; // Lock the ground check out
            return;
        }

        // 2. If we are actively in the middle of Launch, force transition straight to Fall
        if (_currentPlayerState == PlayerState.Launch)
        {
            _currentPlayerState = PlayerState.Fall;
            return;
        }

        // JumpStateTimeout is used here to prevent the player from prematurely transitioning
        // back to grounded state when they initiate a jump. If the player releases the jump
        // button midair, they should remain in the Fall state until the JumpStateTimeout has
        // completed. This is a safety feature to prevent fanning/flickering between states.

        // 3. Normal Fall check (only evaluated if our safety timeout has finished)
        if (!_movementController.IsGrounded() && _jumpStateTimeout <= 0f)
        {
            _currentPlayerState = PlayerState.Fall;
            return;
        }

        // 4. Impact state transition (when landing from fall)
        if (_movementController.HasImpactTimeLeft() && _lastPlayerState == PlayerState.Fall && _currentPlayerState != PlayerState.Impact && _jumpStateTimeout <= 0f)
        {
            _currentPlayerState = PlayerState.Impact;
            _impactStateTimeout = _impactIgnoreGroundDuration; // Lock state evaluation during impact
            return;
        }

        // 5. Grounded state transitions (only after impact timeout completes) and Normal grounded state transitions (when not in impact state)
        if (_impactStateTimeout <= 0f && _jumpStateTimeout <= 0f)
        {
            switch(gaitState)
            {
                case PlayerInputReader.GaitState.Crouching:
                    _currentPlayerState = PlayerState.Crouching;
                    break;
                case PlayerInputReader.GaitState.Walking:
                    _currentPlayerState = PlayerState.Walking;
                    break;
                case PlayerInputReader.GaitState.Standing:
                    _currentPlayerState = PlayerState.Standing;
                    break;
                case PlayerInputReader.GaitState.Running:
                    _currentPlayerState = PlayerState.Running;
                    break;
                default:
                    _currentPlayerState = PlayerState.Standing;
                    break;
            }
        }

        _lastPlayerState = _currentPlayerState;
    }
}
