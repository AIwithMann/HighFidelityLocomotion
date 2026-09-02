using UnityEngine;
using UnityEngine.InputSystem;
public enum PlayerState
{
    Standing = 0,
    Crouching = 1,
    Walking = 2,
    Running = 3,
    Sprinting = 4,
    Jumping = 5,
    Airborne = 6
}

public class PlayerMasterScript : MonoBehaviour
{
    

    
    [Header("Global Parameters")]
    [SerializeField] private LayerMask _groundMask;
    [SerializeField] private Vector2 _rotation;
    

    [Header("Component References")]
    [SerializeField] private PlayerInputReader _inputReader;
    [SerializeField] private PlayerMovement _movementController;
    [SerializeField] private PlayerCameraController _cameraController;
    [SerializeField] private PlayerAnimationController _animationController;
    [SerializeField] private PlayerFootIK _footIK;
    [SerializeField] private PlayerHeadIK _headIK;

    private PlayerState _playerState;
    private float _jumpStateTimeout = 0f;
    private const float JUMP_IGNORE_GROUND_DURATION = 0.15f; // Safety window to prevent ground check flicker

    private PlayerState _previousPlayerState;
    private int _stateFrameCount = 0;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if (_inputReader == null) _inputReader = GetComponent<PlayerInputReader>();
        if (_movementController == null) _movementController = GetComponent<PlayerMovement>();
        if (_cameraController == null) _cameraController = GetComponent<PlayerCameraController>();
        if (_animationController == null) _animationController = GetComponent<PlayerAnimationController>();
        if (_footIK == null) _footIK = GetComponent<PlayerFootIK>();
        if (_headIK == null) _headIK = GetComponent<PlayerHeadIK>();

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
        _inputReader.ResetTemporaryStates(_playerState);
        _inputReader.ReadInput();
        PlayerInputReader.PlayerInputData inputData = _inputReader.GetInputData();
        ChangeState(inputData.gaitState, inputData.jumpRequested,  inputData.moveInput);
        if (_playerState == _previousPlayerState)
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
            _previousPlayerState = _playerState;
            _stateFrameCount = 1; // Count this initial frame
        }
        _movementController.HandleMovementAndRotation(
            _playerState,
            inputData.jumpRequested,
            inputData.isUsingFirstPersonCamera,
            inputData.shouldChangeCamera,
            inputData.moveDirection,
            inputData.lookDelta,
            _cameraController
        );
        _footIK.SetState(_playerState);
        _headIK.SetState(_playerState);
        _cameraController.HandleRotationAndFOV(
            _playerState,
            inputData.lookDelta,
            inputData.isUsingFirstPersonCamera,
            inputData.gaitState,
            inputData.moveDirection,
            _movementController.IsHandshakingRotation(),
            _movementController.IsWaitingForAirborneHandshakeDelay()
        );
        
        
        // Only update camera priority when mode changes
        if (inputData.shouldChangeCamera)
            _cameraController.UpdateCameraView(inputData.isUsingFirstPersonCamera);

        _animationController.HandleAnimation(_playerState, _movementController.Velocity, _movementController.DistanceToGround(), inputData.moveInput);
    }
    
    /// <summary>
    /// Updates player state based on input, grounded status, and jump initiation.
    /// </summary>
    private void ChangeState(PlayerInputReader.GaitState gaitState, bool jumpRequested,  Vector2 moveInput)
    {
        // Tick down our safety timer
        if (_jumpStateTimeout > 0f)
        {
            _jumpStateTimeout -= Time.deltaTime;
        }

        // 1. Trigger Jump Phase
        if (jumpRequested && _playerState != PlayerState.Airborne && _playerState != PlayerState.Jumping)
        {
            Debug.Log("NIGGGER");
            _playerState = PlayerState.Jumping;
            _jumpStateTimeout = JUMP_IGNORE_GROUND_DURATION; // Lock the ground check out
            return;
        }

        // 2. If we are actively in the middle of jumping, force transition straight to Airborne
        if (_playerState == PlayerState.Jumping)
        {
            _playerState = PlayerState.Airborne;
            return;
        }

        // JumpStateTimeout is used here to prevent the player from prematurely transitioning
        // back to grounded state when they initiate a jump. If the player releases the jump
        // button midair, they should remain in the airborne state until the JumpStateTimeout has
        // completed. This is a safety feature to prevent fanning/flickering between states.

        // 3. Normal Airborne check (only evaluated if our safety timeout has finished)
        if (!_movementController.IsGrounded() && _jumpStateTimeout <= 0f)
        {
            _playerState = PlayerState.Airborne;
            return;
        }
        
        // 4. Grounded states (Guaranteed safe from fanning/flickering)
        if (_jumpStateTimeout <= 0f)
        {
            switch(gaitState)
            {
                case PlayerInputReader.GaitState.Crouching:
                    _playerState = PlayerState.Crouching;
                    break;
                case PlayerInputReader.GaitState.Sprinting:
                    _playerState = PlayerState.Sprinting;
                    break;
                case PlayerInputReader.GaitState.Walking:
                    _playerState = PlayerState.Walking;
                    break;
                case PlayerInputReader.GaitState.Standing:
                    _playerState = PlayerState.Standing;
                    break;
                case PlayerInputReader.GaitState.Running:
                    _playerState = PlayerState.Running;
                    break;
                default:
                    _playerState = PlayerState.Standing;
                    break;
            }
        }
    }
}
