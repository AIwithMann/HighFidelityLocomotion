# TheWoods Project - Complete Documentation for Non-Technical Partners

## Project Overview

This is a **Unity 3D game project** featuring a sophisticated player character controller with advanced animation and movement systems. The project demonstrates professional game development techniques including:

- **Character Movement**: Walking, running, crouching, jumping, and falling
- **Camera System**: First-person and third-person camera views
- **Animation System**: Complex state-based animations with blend trees
- **Inverse Kinematics (IK)**: Realistic foot placement and head tracking
- **Input Handling**: Modern Unity Input System integration

---

## Game Development Basics (For Complete Beginners)

### What is Unity?
Unity is a **game engine** - software that provides tools to create games. Think of it like Microsoft Word for documents, but for games. It handles:
- **Rendering**: Drawing 3D graphics on screen
- **Physics**: Simulating gravity, collisions, movement
- **Animation**: Making characters move and react
- **Input**: Processing keyboard, mouse, controller inputs

### What is C#?
C# (pronounced "C-sharp") is the **programming language** used in Unity. It's how we tell the game what to do. Every `.cs` file contains C# code.

### Key Unity Concepts

#### GameObject
Everything in a Unity scene is a GameObject - the player, cameras, trees, etc. GameObjects can have **Components** attached to them.

#### Components
Components are like building blocks that give GameObjects functionality:
- **Transform**: Position, rotation, scale
- **Renderer**: Makes it visible
- **Collider**: Handles physics collisions
- **Script**: Custom behavior (our C# code)

#### MonoBehaviour
All our scripts inherit from MonoBehaviour. This is Unity's base class that allows scripts to:
- Be attached to GameObjects
- Use Unity's built-in functions like `Start()`, `Update()`
- Access Unity's systems

#### The Update Loop
Unity runs a continuous loop called the "game loop":
```
Start() → Update() → Physics → Rendering → Update() → ...
```
- **Start()**: Runs once when the game begins
- **Update()**: Runs every frame (60+ times per second)

---

## Project Architecture

### Component Overview

The player character is controlled by multiple specialized scripts that work together:

```
PlayerMasterScript (The Brain)
├── PlayerInputReader (Input Handler)
├── PlayerMovement (Physics & Movement)
├── PlayerRotation (Character Rotation)
├── PlayerCameraController (Camera System)
├── PlayerAnimationController (Animation Control)
├── PlayerFootIK (Foot Placement)
└── PlayerHeadIK (Head Looking)
```

### Data Flow

```
User Input → InputReader → MasterScript → Individual Controllers → Character Action
```

---

## Line-by-Line Code Explanations

## 1. PlayerMasterScript.cs - The Central Controller

This script is the "brain" that coordinates all other systems.

### Key Concepts Explained

```csharp
using UnityEngine;
using UnityEngine.InputSystem;
```
- **using**: Imports Unity's libraries so we can use their functionality
- **UnityEngine**: Core Unity engine
- **UnityEngine.InputSystem**: Modern input handling system

```csharp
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
```
- **enum**: Enumeration - a custom type with named values
- **PlayerState**: Defines all possible states the character can be in
- **= 0, = 1, etc.**: Optional numeric values (0-7 in this case)
- **Purpose**: Helps track what the character is doing at any moment

```csharp
public class PlayerMasterScript : MonoBehaviour
```
- **public class**: Defines a class that can be accessed by other scripts
- **PlayerMasterScript**: The name of our script
- **: MonoBehaviour**: Inherits from Unity's base class (required for Unity scripts)

```csharp
[Header("Global Parameters")]
[SerializeField] private LayerMask _groundMask;
[SerializeField] private Vector2 _rotation;
```
- **[Header("...")**: Creates a labeled section in Unity's Inspector window
- **[SerializeField]**: Makes private variables visible/editable in Unity Editor
- **private**: Can only be accessed within this script (good practice)
- **LayerMask**: Used to identify which layers (types of objects) to interact with
- **Vector2**: A 2D vector (x, y) - used for rotation values here

```csharp
[Header("Component References")]
[SerializeField] private PlayerInputReader _inputReader;
[SerializeField] private PlayerMovement _movementController;
[SerializeField] private PlayerRotation _rotationController;
[SerializeField] private PlayerCameraController _cameraController;
[SerializeField] private PlayerAnimationController _animationController;
[SerializeField] private PlayerFootIK _footIK;
[SerializeField] private PlayerHeadIK _headIK;
```
- **Component References**: Variables that hold references to other scripts
- **PlayerInputReader**: The type of script we're referencing
- **_inputReader**: The variable name (underscore prefix indicates private field)
- **Purpose**: Allows this script to communicate with other player systems

```csharp
[Header("Timing Parameters")]
[SerializeField] private float _jumpIgnoreGroundDuration = 0.15f;
[SerializeField] private float _impactIgnoreGroundDuration = 0.5f;
```
- **float**: Floating-point number (decimal values)
- **_jumpIgnoreGroundDuration**: Time (in seconds) to ignore ground detection after jumping
- **= 0.15f**: Default value (0.15 seconds)
- **Purpose**: Prevents flickering between states during quick transitions

```csharp
private PlayerState _currentPlayerState;
private PlayerState _lastPlayerState;
```
- **private variables**: Internal tracking of player states
- **_currentPlayerState**: What state we're in right now
- **_lastPlayerState**: What state we were in before (for comparison)

```csharp
private float _jumpStateTimeout = 0f;
private float _impactStateTimeout = 0f;
```
- **Timeout variables**: Counters that decrease over time
- Used to create "safety windows" where certain checks are disabled
- **Purpose**: Prevents rapid state changes that would look glitchy

```csharp
private const float JUMP_IGNORE_GROUND_DURATION = 0.15f;
private const float IMPACT_IGNORE_GROUD_DURATION = 0.15f;
```
- **const**: Constant - value cannot be changed after compilation
- **Purpose**: Defines fixed values used throughout the code
- **Why both?**: One is variable (can be adjusted), one is constant (fixed)

```csharp
private PlayerState _previousPlayerState;
private int _stateFrameCount = 0;
```
- **_previousPlayerState**: Tracks state for logging purposes
- **_stateFrameCount**: Counts how many frames we've been in current state
- **Purpose**: Debugging and optimization

```csharp
void Start()
{
    if (_inputReader == null) _inputReader = GetComponent<PlayerInputReader>();
    if (_movementController == null) _movementController = GetComponent<PlayerMovement>();
    if (_rotationController == null) _rotationController = GetComponent<PlayerRotation>();
    if (_cameraController == null) _cameraController = GetComponent<PlayerCameraController>();
    if (_animationController == null) _animationController = GetComponent<PlayerAnimationController>();
    if (_footIK == null) _footIK = GetComponent<PlayerFootIK>();
    if (_headIK == null) _headIK = GetComponent<PlayerHeadIK>();
```
- **void Start()**: Unity function called once when game starts
- **if (...)**: Conditional statement - checks if condition is true
- **== null**: Checks if variable is empty/not assigned
- **GetComponent<...>()**: Unity function to find a component on the same GameObject
- **Purpose**: Automatically finds and assigns required components if not set manually

```csharp
    if (_movementController != null) _movementController.SetGroundMask(_groundMask);
    if (_footIK != null) _footIK.SetGroundMask(_groundMask);
```
- **!= null**: Checks if component exists (not empty)
- **.SetGroundMask(...)**: Calling a function on another script
- **Purpose**: Shares ground detection settings with other systems

```csharp
    if (_cameraController != null)
    {
        _cameraController.UpdateCameraView(true); // Default to First Person
    }
```
- **{ }**: Code block - groups multiple statements
- **// Default to First Person**: Comment - ignored by computer, for humans
- **true**: Boolean value (opposite is false)
- **Purpose**: Sets camera to first-person view by default

```csharp
    Cursor.lockState = CursorLockMode.Locked;
    Cursor.visible = false;
```
- **Cursor.lockState**: Controls mouse cursor behavior
- **Locked**: Hides cursor and keeps it centered (good for FPS games)
- **Cursor.visible**: Shows/hides the cursor
- **Purpose**: Standard FPS game setup

```csharp
    _headIK.SetHeadAnchor(_cameraController.HeadAnchor);
}
```
- **SetHeadAnchor(...)**: Custom function in HeadIK script
- **_cameraController.HeadAnchor**: Accessing a public property from another script
- **Purpose**: Connects head tracking to camera system

```csharp
void Update()
{
    if(Keyboard.current.tKey.isPressed){
        Time.timeScale = Time.timeScale == 1.0f? 0.2f: 1.0f;
    }
```
- **void Update()**: Unity function called every frame
- **Keyboard.current.tKey**: Accessing the 'T' key on keyboard
- **.isPressed**: Checks if key is currently held down
- **Time.timeScale**: Controls game speed (1.0 = normal, 0.2 = slow motion)
- **? :**: Ternary operator - shorthand if/else (condition ? true_value : false_value)
- **Purpose**: Debug feature - press T to slow down time

```csharp
    _inputReader.ResetTemporaryStates(_currentPlayerState);
    _inputReader.ReadInput();
```
- **.ResetTemporaryStates(...)**: Clears one-frame input flags
- **.ReadInput()**: Processes keyboard/mouse input
- **Purpose**: Gets fresh input data each frame

```csharp
    PlayerInputReader.PlayerInputData inputData = _inputReader.GetInputData();
```
- **PlayerInputData**: A custom data structure (struct) defined in InputReader
- **inputData**: Variable to store the input data
- **Purpose**: Captures all input data in one organized package

```csharp
    ChangeState(inputData.gaitState, inputData.jumpRequested, inputData.moveInput);
```
- **ChangeState(...)**: Custom function to update player state
- **inputData.gaitState**: Walking/running/crouching status
- **inputData.jumpRequested**: Whether player pressed jump
- **inputData.moveInput**: Direction player wants to move
- **Purpose**: Updates character state based on input

```csharp
    if (_currentPlayerState == _previousPlayerState)
    {
        _stateFrameCount++;
    }
```
- **==**: Comparison operator (checks equality)
- **++**: Increment operator (adds 1)
- **Purpose**: Counts how long we've been in current state

```csharp
    else
    {
        if (_stateFrameCount > 0)
        {
            Debug.Log($"<color=cyan>{_previousPlayerState}</color> x{_stateFrameCount}");
        }
        _previousPlayerState = _currentPlayerState;
        _stateFrameCount = 1;
    }
```
- **else**: Runs when if condition is false
- **Debug.Log(...)**: Prints message to Unity console
- **$**: String interpolation - inserts variables into string
- **<color=cyan>**: Makes text cyan in console
- **Purpose**: Logs state changes for debugging

```csharp
    _movementController.HandleMovement(_currentPlayerState, inputData.jumpRequested, inputData.moveDirection);
```
- **.HandleMovement(...)**: Function to process character movement
- **Passing multiple values**: State, jump request, movement direction
- **Purpose**: Tells movement system what to do this frame

```csharp
    _rotationController.HandleRotation(
        inputData.isUsingFirstPersonCamera,
        inputData.shouldChangeCamera,
        _cameraController,
        _currentPlayerState,
        inputData.lookDelta,
        inputData.moveDirection
    );
```
- **Multi-line function call**: Broken across lines for readability
- **Passing many parameters**: Camera mode, camera change flag, camera reference, state, look input, movement direction
- **Purpose**: Handles character rotation logic

```csharp
    _cameraController.HandleRotationAndFOV(
        _currentPlayerState,
        inputData.lookDelta,
        inputData.isUsingFirstPersonCamera,
        inputData.gaitState,
        inputData.moveDirection,
        _rotationController.IsHandshakingRotation(),
        _rotationController.IsWaitingForFallHandshakeDelay()
    );
```
- **HandleRotationAndFOV**: Camera rotation and field of view
- **Field of View (FOV)**: How wide/narrow the camera sees
- **IsHandshakingRotation()**: Asking rotation controller if it's transitioning
- **Purpose**: Updates camera behavior

```csharp
    _footIK.SetState(_currentPlayerState);
    _headIK.SetState(_currentPlayerState);
```
- **IK Systems**: Inverse Kinematics - procedural animation
- **SetState**: Tells each IK system what the player is doing
- **Purpose**: IK systems adjust based on player state

```csharp
    if (inputData.shouldChangeCamera)
        _cameraController.UpdateCameraView(inputData.isUsingFirstPersonCamera);
```
- **shouldChangeCamera**: Flag set when player switches camera modes
- **UpdateCameraView**: Switches between first/third person
- **Purpose**: Only updates camera when mode actually changes

```csharp
    _animationController.HandleAnimation(_currentPlayerState, _movementController.Velocity, _movementController.DistanceToGround(), inputData.moveInput);
}
```
- **HandleAnimation**: Updates animation system
- **Velocity**: How fast character is moving
- **DistanceToGround()**: How far above ground character is
- **Purpose**: Drives character animations

```csharp
private void ChangeState(PlayerInputReader.GaitState gaitState, bool jumpRequested, Vector2 moveInput)
```
- **private void**: Function only accessible within this script, returns no value
- **Parameters**: Input values needed to determine state change
- **Purpose**: Core state machine logic

```csharp
    if (_jumpStateTimeout > 0f)
    {
        _jumpStateTimeout -= Time.deltaTime;
    }
```
- **> 0f**: Greater than zero (f indicates float)
- **-=**: Subtract and assign (same as: _jumpStateTimeout = _jumpStateTimeout - Time.deltaTime)
- **Time.deltaTime**: Time since last frame (in seconds)
- **Purpose**: Counts down the timeout timer

```csharp
    if (jumpRequested && _currentPlayerState != PlayerState.Fall && _currentPlayerState != PlayerState.Launch)
    {
        _currentPlayerState = PlayerState.Launch;
        _jumpStateTimeout = JUMP_IGNORE_GROUND_DURATION;
        return;
    }
```
- **&&**: Logical AND (both conditions must be true)
- **!=**: Not equal to
- **return**: Exits function immediately
- **Purpose**: Initiates jump if requested and not already in air

```csharp
    if (_currentPlayerState == PlayerState.Launch)
    {
        _currentPlayerState = PlayerState.Fall;
        return;
    }
```
- **Purpose**: Transitions from launch (jump start) to fall (airborne)

```csharp
    if (!_movementController.IsGrounded() && _jumpStateTimeout <= 0f)
    {
        _currentPlayerState = PlayerState.Fall;
        return;
    }
```
- **!**: Logical NOT (inverts condition)
- **IsGrounded()**: Function checking if character is on ground
- **Purpose**: Detects when character falls off ledge

```csharp
    if (_movementController.HasImpactTimeLeft() && _lastPlayerState == PlayerState.Fall && _currentPlayerState != PlayerState.Impact && _jumpStateTimeout <= 0f)
    {
        _currentPlayerState = PlayerState.Impact;
        _impactStateTimeout = _impactIgnoreGroundDuration; // Lock state evaluation during impact
        return;
    }
```
- **Complex condition**: Multiple AND checks
- **Purpose**: Triggers landing impact animation when hitting ground

```csharp
    if (_impactStateTimeout <= 0f && _jumpStateTimeout <= 0f)
    {
        switch(gaitState)
        {
            case PlayerInputReader.GaitState.Crouching:
                _currentPlayerState = PlayerState.Crouching;
                break;
```
- **switch**: Multi-way conditional (like multiple if/else if)
- **case**: Specific value to match
- **break**: Exits the switch statement
- **Purpose**: Sets grounded state based on movement mode

```csharp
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
```
- **default**: Fallback case if no other case matches
- **Purpose**: Handles all grounded movement states

```csharp
    _lastPlayerState = _currentPlayerState;
}
```
- **Purpose**: Remembers current state for next frame comparison

---

## 2. PlayerInputReader.cs - Input Handling

This script processes all player input from keyboard and mouse.

```csharp
public class PlayerInputReader : MonoBehaviour
{
    [SerializeField] private InputAction _moveAction;
    [SerializeField] private InputAction _jumpAction;
```
- **InputAction**: Unity's new input system for handling input
- **_moveAction**: Handles WASD movement keys
- **_jumpAction**: Handles jump key (typically spacebar)

```csharp
    [SerializeField] private float _mouseSensitivity = 15f;
    [SerializeField] private float _gaitStateChangeTimerLimit = 0.12f;
```
- **_mouseSensitivity**: How much camera moves per mouse movement
- **_gaitStateChangeTimerLimit**: Minimum time between gait changes (prevents flickering)

```csharp
    private Vector2 _mouseInput;
    private Vector2 _lookDelta;
    private bool _isSprinting;
    private bool _jumpRequested;
    private bool _isCrouching;
    private bool _isUsingFirstPersonCamera = true;
    private bool _shouldChangeCamera;
```
- **Vector2**: 2D vector (x, y coordinates)
- **bool**: Boolean (true/false)
- **_mouseInput**: Raw mouse movement data
- **_lookDelta**: Processed mouse movement for camera
- **_isSprinting**: Whether sprint button is held
- **_jumpRequested**: Whether jump was pressed this frame
- **_isCrouching**: Whether crouching is active
- **_isUsingFirstPersonCamera**: Current camera mode
- **_shouldChangeCamera**: Flag to trigger camera switch

```csharp
    private Vector3 _moveDirection;
    private Vector2 _moveInput;
    private GaitState _gaitState;
```
- **Vector3**: 3D vector (x, y, z coordinates)
- **_moveDirection**: 3D direction character should move
- **_moveInput**: 2D input from WASD keys
- **_gaitState**: Current movement mode (walk/run/crouch/etc.)

```csharp
    public enum GaitState
    {
        Standing,
        Crouching,
        Walking,
        Running,
        Sprinting
    }
```
- **enum**: Custom type for movement modes
- **Purpose**: Categorizes different ways character can move

```csharp
    public struct PlayerInputData
    {
        public Vector3 moveDirection;
        public Vector2 lookDelta;
        public Vector2 moveInput;
        public bool isSprinting;
        public GaitState gaitState;
        public bool jumpRequested;
        public bool isUsingFirstPersonCamera;
        public bool shouldChangeCamera;
    }
```
- **struct**: Data structure (like a class but simpler)
- **PlayerInputData**: Package containing all input data
- **Purpose**: Organizes input data to pass between systems cleanly

```csharp
    void OnEnable()
    {
        _moveAction.Enable();
        _jumpAction.Enable();
    }
    void OnDisable()
    {
        _moveAction.Disable();
        _jumpAction.Disable();
    }
```
- **OnEnable**: Called when script/component is enabled
- **OnDisable**: Called when script/component is disabled
- **Enable/Disable**: Turns input actions on/off
- **Purpose**: Properly manages input system lifecycle

```csharp
    public void ReadInput()
    {
        _moveInput = _moveAction.ReadValue<Vector2>();
        Vector3 localMove = new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;
        _moveDirection = (transform.forward * localMove.z) + (transform.right * localMove.x);
```
- **ReadValue<Vector2>()**: Gets 2D input value (WASD)
- **new Vector3(...)**: Creates new 3D vector
- **.normalized**: Converts to unit vector (length = 1)
- **transform.forward**: Character's forward direction
- **transform.right**: Character's right direction
- **Purpose**: Converts 2D input into 3D world-space movement direction

```csharp
        bool _runRequested = Keyboard.current.leftShiftKey.isPressed;
        if(Keyboard.current.cKey.wasPressedThisFrame) { _isCrouching = !_isCrouching; }
```
- **Keyboard.current.leftShiftKey**: Left shift key
- **.isPressed**: Currently held down
- **Keyboard.current.cKey**: C key
- **.wasPressedThisFrame**: Just pressed this frame (not held)
- **!**: Toggle (flip between true/false)
- **Purpose**: Detects run and crouch inputs

```csharp
        if (_isCrouching){_gaitState = GaitState.Crouching;}
        else if(_runRequested && _moveDirection != Vector3.zero){_gaitState = GaitState.Running;}
        else if(_moveDirection == Vector3.zero){_gaitState = GaitState.Standing;}
        else if(_moveDirection != Vector3.zero){_gaitState = GaitState.Walking;}
```
- **if/else if chain**: Multiple conditions checked in order
- **Vector3.zero**: Vector with all zeros (0, 0, 0) - no movement
- **Purpose**: Determines movement mode based on input

```csharp
        _jumpRequested = _jumpAction.WasPressedThisFrame();
```
- **WasPressedThisFrame**: Detects single key press
- **Purpose**: Jump should only trigger once per press

```csharp
        if (Keyboard.current.vKey.wasPressedThisFrame)
        {
            _isUsingFirstPersonCamera = !_isUsingFirstPersonCamera;
            _shouldChangeCamera = true;
        }
```
- **V key**: Toggles camera mode
- **_shouldChangeCamera**: Signals camera switch to other systems
- **Purpose**: Switch between first/third person view

```csharp
        if(Mouse.current != null)
        {
            _mouseInput = Mouse.current.delta.ReadValue();
            _lookDelta = _mouseInput * _mouseSensitivity * Time.deltaTime;
        }
    }
```
- **Mouse.current**: Access to mouse
- **delta**: Change in mouse position since last frame
- **Time.deltaTime**: Scales by frame time for consistent speed
- **Purpose**: Processes mouse movement for camera control

```csharp
    public PlayerInputData GetInputData()
    {
        PlayerInputData data = new PlayerInputData
        {
            moveDirection = _moveDirection,
            lookDelta = _lookDelta,
            moveInput = _moveInput,
            gaitState = _gaitState,
            jumpRequested = _jumpRequested,
            isUsingFirstPersonCamera = _isUsingFirstPersonCamera,
            shouldChangeCamera = _shouldChangeCamera
        };
        return data;
    }
```
- **new PlayerInputData { ... }**: Creates and populates data structure
- **Purpose**: Packages all input data for other systems

```csharp
    public void ResetTemporaryStates(PlayerState playerState)
    {
        _shouldChangeCamera = false;
        if(_jumpRequested && playerState == PlayerState.Fall)
        {
            _jumpRequested = false;
        }else if(_jumpRequested ){
            _jumpRequested = true;
        }
        else{
            _jumpRequested = false;
        }
    }
}
```
- **Purpose**: Clears one-frame flags (camera change, jump request)
- **Special logic**: Keeps jump true if in fall state (prevents early cancellation)

---

## 3. PlayerMovement.cs - Physics and Movement

Handles character physics, gravity, jumping, and ground detection.

```csharp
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
```
- **#region**: Organizes code into collapsible sections
- **Constants**: Fixed values used throughout
- **RESPAWN_***: Position where player respawns after falling
- **FALL_TIMEOUT**: How long before respawning
- **GROUNDED_VELOCITY**: Downward force when on ground (keeps character grounded)
- **GROUND_CHECK_MAX_DISTANCE**: How far to check for ground
- **Fall_SPEED_MULTIPLIER**: Movement speed reduction while falling

```csharp
    #region Serialized Fields
    [SerializeField] private float _moveSpeed = 1f;
    [SerializeField] private float _acceleration = 1f;
    [SerializeField] private float _deceleration = 1f;
    [SerializeField] private float _jumpHeight = 2f;
    [SerializeField] private float _gravity = -9.81f;
    [SerializeField] private float _gravityMultiplier = 1.2f;
    [SerializeField] private float _rayCastLength = 1.5f;
```
- **_moveSpeed**: Base movement speed
- **_acceleration**: How quickly speed increases
- **_deceleration**: How quickly speed decreases
- **_jumpHeight**: How high character jumps
- **_gravity**: Downward force (Earth's gravity is -9.81)
- **_gravityMultiplier**: Multiplier to make gravity feel heavier/lighter
- **_rayCastLength**: Distance for slope detection

```csharp
    [SerializeField] private CharacterController _characterController;
    [SerializeField] private Transform _groundCheck;
    [SerializeField] private float _groundDistance;
    [SerializeField] private Animator _animator;

    [Header("Impact Transition")]
    [SerializeField] private float _impactTransitoinDuration = 1f;
    [SerializeField] private float _impactPredictionBuffer = 0.1f;
    [SerializeField] private float _maxFallPredictionDistance = 50f;
```
- **CharacterController**: Unity component for character collision/movement
- **Transform**: Position, rotation, scale component
- **_groundCheck**: Transform used as origin for ground detection
- **_groundDistance**: Radius for ground check sphere
- **Animator**: Unity animation system component
- **_impactTransitoinDuration**: Duration of impact transition animation
- **_impactPredictionBuffer**: Time buffer for predicting impact
- **_maxFallPredictionDistance**: Maximum distance to predict fall impact

```csharp
    #region Private Fields
    private LayerMask _groundMask;
    private float _timeNotGrounded;
    private float _verticalVelocity;
    private PlayerState _currentState;
    private bool _isSkiding;
```
- **_groundMask**: Which layers count as ground
- **_timeNotGrounded**: How long character has been airborne
- **_verticalVelocity**: Up/down speed
- **_currentState**: Current player state
- **_isSkiding**: Whether character is skidding

```csharp
    // Accumulates ONE frame's worth of (axis-corrected) displacement, written only in
    // OnAnimatorMove and consumed/cleared exactly once per frame in HandleMovement.
    private Vector3 _rootMotionDisplacement = Vector3.zero;

    private float _previousCorrectedBodyY;
    private float _animationDeltaY;
    private bool _jumpBodyInitialized;
```
- **_rootMotionDisplacement**: Movement from animation (root motion)
- **Vector3.zero**: Empty vector (0, 0, 0)
- **_previousCorrectedBodyY**: Previous frame's body Y position for jump tracking
- **_animationDeltaY**: Change in body Y position from animation
- **_jumpBodyInitialized**: Whether jump body tracking has been initialized
- **Purpose**: Accumulates animation-driven movement and tracks jump animation

```csharp
    #region Public Properties
    public Vector3 Velocity { get; private set; }
    public bool IsSkidding => _isSkiding;
```
- **Properties**: Special methods that look like variables
- **get**: Read access
- **private set**: Only this script can write to it
- **=>**: Expression-bodied property (shorthand)
- **Purpose**: Exposes data to other scripts safely

```csharp
    private void Start()
    {
        if (_animator == null) _animator = GetComponent<Animator>();
        // Ensure root motion is enabled by default for grounded states
        _animator.applyRootMotion = true;
    }
```
- **applyRootMotion**: Lets animation drive character position
- **true**: Enabled by default for all states
- **Purpose**: Initialization

```csharp
    public bool IsGrounded()
    {
        return Physics.CheckSphere(_groundCheck.position, _groundDistance, _groundMask);
    }
```
- **Physics.CheckSphere**: Checks if sphere overlaps colliders
- **_groundCheck.position**: Center of sphere
- **_groundDistance**: Radius of sphere
- **_groundMask**: Only check objects on these layers
- **Purpose**: Detects if character is standing on something

```csharp
    public void SetGroundMask(LayerMask groundMask)
    {
        _groundMask = groundMask;
    }
```
- **Purpose**: Sets which layers count as ground

```csharp
    public bool HasImpactTimeLeft()
    {
        float leftFootTimeToImpact = CalculateTimeToImpact(HumanBodyBones.LeftFoot);
        float rightFootTimeToImpact = CalculateTimeToImpact(HumanBodyBones.RightFoot);
        
        float maxTimeToImpact = Mathf.Max(leftFootTimeToImpact, rightFootTimeToImpact);

        return maxTimeToImpact <= (_impactTransitoinDuration + _impactPredictionBuffer);
    }
```
- **CalculateTimeToImpact**: Calculates time until foot hits ground
- **Mathf.Max**: Gets larger of two values
- **Purpose**: Predicts when character will land for impact animation timing

```csharp
    public float DistanceToGround()
    {
        if (Physics.Raycast(_groundCheck.position, Vector3.down, out RaycastHit hit, GROUND_CHECK_MAX_DISTANCE, _groundMask))
        {
            return hit.distance;
        }
        return float.MaxValue;
    }
```
- **Physics.Raycast**: Shoots invisible line and detects what it hits
- **Vector3.down**: Direction pointing down
- **out RaycastHit hit**: Outputs information about what was hit
- **hit.distance**: Distance to hit point
- **float.MaxValue**: Very large number (essentially infinity)
- **Purpose**: Measures distance to ground below character

```csharp
    public void HandleMovement(PlayerState state, bool jumpRequested, Vector3 moveDirection)
    {
        // Detect state changes for root motion control
        if (_currentState != state)
        {
            // Keep root motion enabled for all states - animation drives both grounded and jump motion
            // Root motion will be consumed differently based on state
            _animator.applyRootMotion = true;
            _currentState = state;
        }

        HandleGravity(jumpRequested);
        HandleMovementActual(moveDirection, state);
    }
```
- **Purpose**: Main movement handler called each frame
- **State change detection**: Keeps root motion enabled for all states
- **Root motion consumption**: Different handling for grounded vs jump states

```csharp
    private bool IsJumpState(PlayerState state)
    {
        return state == PlayerState.Launch || state == PlayerState.Fall || state == PlayerState.Impact;
    }
```
- **||**: Logical OR (true if any condition is true)
- **Purpose**: Identifies airborne states

```csharp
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
```
- **hit.normal**: Direction surface is facing (upward for flat ground)
- **Vector3.ProjectOnPlane**: Flattens vector onto surface
- **Purpose**: Adjusts movement to follow slopes

```csharp
    private void HandleGravity(bool jumpRequested)
    {
        if (IsGrounded() && _verticalVelocity < 0)
        {
            _timeNotGrounded = 0f;
            _verticalVelocity = GROUNDED_VELOCITY;

            if (jumpRequested)
            {
                // _verticalVelocity = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
            }
        }
```
- **GROUNDED_VELOCITY**: Small downward force keeps character on ground
- **Mathf.Sqrt**: Square root function (commented out - jump now animation-driven)
- **Purpose**: Handles ground detection and jump initiation

```csharp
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
```
- **+=**: Add and assign
- **Gravity accumulation**: Velocity increases downward over time
- **Purpose**: Handles falling physics and respawn

```csharp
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
```
- **enabled**: Turns component on/off
- **transform.position**: Character's world position
- **Purpose**: Resets character to spawn point

```csharp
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
```
- **HumanBodyBones**: Unity's human bone enumeration
- **GetBoneTransform**: Gets transform of specific bone
- **Physics.Raycast**: Shoots line to detect ground
- **h**: Height above ground
- **v**: Vertical velocity
- **g**: Gravity
- **d**: Discriminant for quadratic equation
- **Purpose**: Calculates time until foot hits ground using physics formula

```csharp
    private void HandleMovementActual(Vector3 moveDirection, PlayerState state)
    {
        float inputMagnitude = moveDirection.magnitude;
        Vector3 finalMovementDisplacement = Vector3.zero;
```
- **.magnitude**: Length of vector (speed)
- **finalMovementDisplacement**: Total movement to apply this frame
- **Purpose**: Actual movement calculation

```csharp
        if (state == PlayerState.Fall || state == PlayerState.Launch || state == PlayerState.Impact)
        {
            // Animation-driven movement for jump states
            // Consume root motion displacement accumulated in OnAnimatorMove
            // This includes the full Y axis motion from the jump animation
            finalMovementDisplacement = _rootMotionDisplacement;

            // Calculate velocity from animation displacement for state machine consumers
            float animationVerticalVelocity = Time.deltaTime > 0f ? _animationDeltaY / Time.deltaTime : 0f;
            Vector3 animationHorizontalVelocity = (finalMovementDisplacement - Vector3.up * _animationDeltaY) / Time.deltaTime;
            Velocity = animationHorizontalVelocity + Vector3.up * animationVerticalVelocity;
        }
```
- **Animation-driven movement**: Jump motion comes from animation
- **_animationDeltaY**: Vertical movement from animation this frame
- **Velocity calculation**: Derives velocity from animation displacement
- **Purpose**: Handles movement while jumping/falling using root motion

```csharp
        else
        {
            Vector3 targetVelocity = moveDirection * _moveSpeed;
            float speedChangeRate;
```
- **targetVelocity**: Desired velocity based on input
- **speedChangeRate**: How fast to accelerate/decelerate
- **Purpose**: Grounded movement setup

```csharp
            if (moveDirection.magnitude > 0.1f && Velocity.magnitude > 0.1f)
            {
                float directionalAgreement = Vector3.Dot(Velocity.normalized, moveDirection);
                if (directionalAgreement < -0.6f && Velocity.magnitude > 2.0f)
                {
                    _isSkiding = _animator.GetFloat("Speed") > 1.5f;
                }
            }
```
- **Vector3.Dot**: Dot product (measures alignment between vectors)
- **.normalized**: Converts to unit vector
- **directionalAgreement**: -1 to 1 (opposite to same direction)
- **< -0.6f**: Moving mostly opposite direction
- **Purpose**: Detects when character should skid (sudden direction change)

```csharp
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
```
- **? :**: Ternary operator (if input, accelerate; else decelerate)
- **_deceleration * 3.0f**: Faster deceleration when skidding
- **Vector3.zero**: Stop movement
- **.sqrMagnitude**: Squared length (faster than magnitude for comparisons)
- **Purpose**: Handles acceleration, deceleration, and skidding

```csharp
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
```
- **Root motion**: Animation drives movement
- **Convert displacement to velocity**: For consistent handling
- **Purpose**: Calculates final grounded movement

```csharp
        _characterController.Move(finalMovementDisplacement);
        _rootMotionDisplacement = Vector3.zero;
    }
```
- **Move**: Applies movement to character controller
- **Reset buffer**: Clear accumulated root motion
- **Purpose**: Apply movement and prepare for next frame

```csharp
    /// <summary>
    /// Captures root motion translation from the animator. Only ACCUMULATES into
    /// _rootMotionDisplacement -- does NOT move the CharacterController itself.
    /// Movement is applied exactly once, later, in HandleMovement.
    ///
    /// X and Z are swapped to account for the 90° orientation offset in GASP animations
    /// (orientationOffsetY: 90 in import settings), which causes the animation's forward
    /// to be aligned with Unity's +X axis instead of +Z.
    ///
    /// During jump states, we consume the full root motion (including Y) from the animation
    /// to drive the character's vertical trajectory.
    /// </summary>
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
```
- **OnAnimatorMove**: Unity callback when animation moves root
- **deltaPosition**: Movement from animation this frame
- **Corrected delta**: Fixes orientation mismatch (X/Z swap for 90° offset)
- **Body position tracking**: Tracks Y delta for jump velocity calculation
- **Purpose**: Captures animation-driven movement for both grounded and jump states

---

## 4. PlayerAnimationController.cs - Animation System

Controls character animations based on state and input.

```csharp
public class PlayerAnimationController : MonoBehaviour
{
    #region Constants
    private const int AIR_STATE_GROUNDED = 0;
    private const int AIR_STATE_Launch = 1;
    private const int AIR_STATE_FALLING = 2;
```
- **Air states**: Different jump/fall animation states
- **Purpose**: Categorizes airborne animation states

```csharp
    [SerializeField] private Animator _animator;
    [SerializeField] private float _distanceThresholdForJumpLandingAnimation = 2.0f;
    [SerializeField] private float _interpolationTime = 0.1f;
```
- **_distanceThreshold**: Height for landing animation
- **_interpolationTime**: How fast parameters blend

```csharp
    [Header("Foot Tracking Settings")]
    [SerializeField] private LayerMask _groundMask;
    [SerializeField] private float _switchThreshold = 0.05f;
    [SerializeField] private float _raycastDistance = 2f;
```
- **Foot tracking**: Detects which foot is forward
- **Purpose**: Animation phase detection

```csharp
    [SerializeField] private Transform _leftFootBone;
    [SerializeField] private Transform _rightFootBone;
```
- **Foot bones**: References to foot transforms in skeleton
- **Purpose**: Foot tracking and IK

```csharp
    [SerializeField] private int _locomotionLayerIndex = 0;
    [SerializeField] private float _contactThreshold = 0.2f;
    [SerializeField] private int _directionCommitFrames = 5;
```
- **_locomotionLayerIndex**: Which animation layer
- **_contactThreshold**: Foot contact detection threshold
- **_directionCommitFrames**: Frames to hold direction before committing
- **Purpose**: Animation layer and timing settings

```csharp
    private int _airState;
    private bool _leadFootIsLeft = true;
    private float _lastMoveX = 0f;
    private float _lastMoveZ = 0f;
```
- **_airState**: Current airborne animation state
- **_leadFootIsLeft**: Which foot is forward
- **_lastMoveX/Z**: Last committed movement direction
- **Purpose**: Animation state tracking

```csharp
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
```
- **Hash values**: Optimized identifiers for animator parameters
- **Purpose**: Fast parameter access (hashing is faster than string names)

```csharp
    private bool _wasStopRequestedLastFrame = false;
    private Vector2 _pendingDirection;
    private int _pendingFrames;
```
- **_wasStopRequestedLastFrame**: Previous frame's stop state
- **_pendingDirection**: Direction being considered
- **_pendingFrames**: How long direction has been held
- **Purpose**: Direction smoothing

```csharp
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
```
- **Eight directions**: Forward, diagonal, right, etc.
- **0.7071f**: 1/√2 (45-degree diagonal)
- **Purpose**: Direction snapping for stop animations

```csharp
    private void Awake()
    {
        _stopRequestedHash = Animator.StringToHash("StopRequested");
        _gaitHash = Animator.StringToHash("Gait");
        _gaitFloatHash = Animator.StringToHash("GaitFloat");
        _speedHash = Animator.StringToHash("Speed");
        _moveXHash = Animator.StringToHash("MoveX");
        _moveZHash = Animator.StringToHash("MoveZ");
        _airStateHash = Animator.StringToHash("AirState");
    }
```
- **Awake**: Called before Start (initialization)
- **StringToHash**: Converts string to integer hash
- **Purpose**: Pre-calculate hashes for performance

```csharp
    private void Start()
    {
        _leftFootBone = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        _rightFootBone = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
    }
```
- **GetBoneTransform**: Gets transform of specific bone
- **HumanBodyBones.LeftFoot**: Unity's standard bone names
- **Purpose**: Find foot bones in skeleton

```csharp
    public void HandleAnimation(PlayerState state, Vector3 velocity, float distanceToGround, Vector2 moveInput)
    {
        UpdateAirState(state, velocity, distanceToGround);
        UpdateGaitParameter(state);
        UpdateSpeedParameter(moveInput);
        UpdateStopState(moveInput, state);
        UpdateStopTrigger(moveInput);
        UpdateDirectionalInput(moveInput);
    }
```
- **Purpose**: Main animation update - coordinates all animation systems

```csharp
    private void UpdateStopState(Vector2 moveInput, PlayerState state)
    {
        bool hasInput = moveInput.sqrMagnitude > 0.01f;
        if (!hasInput)
        {
            _animator.SetBool(_stopRequestedHash, true);
        }
        else if (hasInput || state == PlayerState.Standing)
        {
            _animator.SetBool(_stopRequestedHash, false);
        }
    }
```
- **SetBool**: Sets boolean parameter in animator
- **Purpose**: Signals when character should stop

```csharp
    private void UpdateStopTrigger(Vector2 moveInput)
    {
        if(!_animator.GetBool(_stopRequestedHash))
        {
            _animator.SetBool("LCP", false);
            _animator.SetBool("RCP", false);
        }
        float contactL = _animator.GetFloat("Contact_L");
        float contactR = _animator.GetFloat("Contact_R");
        if (contactL > contactR && contactL > _contactThreshold)
        {
            _animator.SetBool("LCP", true);
            _animator.SetBool("RCP", false);
        }
        else if (contactR > contactL && contactR > _contactThreshold)
        {
            _animator.SetBool("RCP", true);
            _animator.SetBool("LCP", false);
        }
    }
```
- **GetFloat**: Gets float parameter from animator
- **Contact_L/R**: Foot contact values from animation
- **LCP/RCP**: Left/Right Contact Phase triggers
- **Purpose**: Triggers stop animation at proper foot contact

```csharp
    private float getFootGroundDistance(Transform footBone)
    {
        Vector3 origin = footBone.position + Vector3.up;
        if(Physics.Raycast(origin, Vector3.down, out RaycastHit hit, _raycastDistance, _groundMask))
        {
            return footBone.position.y - hit.point.y;
        }
        return float.MaxValue;
    }
```
- **Purpose**: Measures how far foot is from ground

```csharp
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
```
- **SetInteger**: Sets integer parameter in animator
- **Purpose**: Updates jump/fall animation state

```csharp
    private int DetermineFallState(Vector3 velocity, float distanceToGround)
    {
        if (velocity.y < 0f)
        {
            return distanceToGround > _distanceThresholdForJumpLandingAnimation ? AIR_STATE_FALLING : AIR_STATE_GROUNDED;
        }
        return AIR_STATE_Launch;
    }
```
- **velocity.y < 0f**: Moving downward
- **Purpose**: Chooses fall vs landing animation

```csharp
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
        _animator.SetInteger(_gaitHash, gait);
    }
```
- **switch expression**: Modern C# pattern matching
- **=>**: Maps state to value
- **_**: Default case
- **Purpose**: Updates movement mode in animator

```csharp
    private void UpdateSpeedParameter(Vector2 moveInput)
    {
        if (_animator.GetBool(_stopRequestedHash)) return;
        float targetSpeedParameter = Mathf.Clamp01(moveInput.magnitude);
        _animator.SetFloat(_speedHash, targetSpeedParameter, _interpolationTime , Time.deltaTime);
    }
```
- **Mathf.Clamp01**: Clamps value between 0 and 1
- **SetFloat with time**: Smoothly interpolates parameter
- **Purpose**: Updates movement speed in animator

```csharp
    private void UpdateDirectionalInput(Vector2 moveInput)
    {
        bool stopRequested = _animator.GetBool(_stopRequestedHash);
        if (!stopRequested)
        {
            if (moveInput.magnitude > 0.1f)
            {
                if (Vector2.Angle(moveInput, _pendingDirection) < 10f)
                {
                    _pendingFrames++;
                }
                else
                {
                    _pendingDirection = moveInput;
                    _pendingFrames = 1;
                }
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
```
- **Vector2.Angle**: Angle between two vectors
- **_directionCommitFrames**: Frames to hold direction
- **Purpose**: Smooths direction changes to prevent jitter

```csharp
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
```
- **.normalized**: Unit vector
- **SnapToNearestDirection**: Snaps to 8-way direction
- **Purpose**: Snaps direction when stopping for clean stop animation

```csharp
    private Vector2 SnapToNearestDirection(Vector2 normalizedInput)
    {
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
```
- **foreach**: Loops through array
- **Vector2.Dot**: Measures alignment
- **maxDot**: Highest alignment found
- **Purpose**: Finds closest 8-way direction

---

## 5. PlayerCameraController.cs - Camera System

Manages first/third person cameras and camera behavior.

```csharp
public class PlayerCameraController : MonoBehaviour
{
    private const int CAMERA_PRIORITY_HIGH = 15;
    private const int CAMERA_PRIORITY_LOW = 10;
```
- **Camera priority**: Higher priority camera becomes active
- **Purpose**: Cinemachine camera switching

```csharp
    [SerializeField] private CinemachineCamera _fpVirtualCamera;
    [SerializeField] private CinemachineCamera _tpVirtualCamera;
```
- **CinemachineCamera**: Unity's advanced camera system
- **_fpVirtualCamera**: First-person camera
- **_tpVirtualCamera**: Third-person camera
- **Purpose**: Camera references

```csharp
    [SerializeField] private Transform _headAnchor;
    [SerializeField] private Transform _bHeadAnchor;
```
- **_headAnchor**: Transform that camera follows
- **_bHeadAnchor**: Body head anchor
- **Purpose**: Camera attachment points

```csharp
    public float SensitivityX = 0.15f;
    public float SensitivityY = 0.15f;
    [SerializeField] private float _minTiltY = -35f;
    [SerializeField] private float _maxTiltY = 35f;
```
- **Sensitivity**: Mouse sensitivity for camera rotation
- **_min/maxTiltY**: Up/down look limits
- **Purpose**: Camera control settings

```csharp
    [SerializeField] private float _defaultFOV = 60f;
    [SerializeField] private float _sprintFOV = 75f;
    [SerializeField] private float _fovTransitionSpeed = 6f;
```
- **FOV**: Field of view (how wide camera sees)
- **Sprint FOV**: Wider FOV when sprinting (speed effect)
- **Purpose**: Dynamic FOV settings

```csharp
    private CinemachineCamera _activeCamera;
    private float _cameraYaw;
    private float _cameraPitch;
```
- **_activeCamera**: Currently active camera
- **_cameraYaw**: Left/right rotation
- **_cameraPitch**: Up/down rotation
- **Purpose**: Camera state tracking

```csharp
    public float CameraYaw => _cameraYaw;
    public float CameraPitch => _cameraPitch;
    public Transform HeadAnchor => _headAnchor;
    public bool WasUsingFirstPersonCamera;
```
- **=>**: Read-only properties
- **Purpose**: Expose camera data to other scripts

```csharp
    private void Start()
    {
        if (_headAnchor != null)
        {
            Vector3 currentRot = _headAnchor.localEulerAngles;
            _cameraYaw = currentRot.y;
            _cameraPitch = currentRot.x;
        }
        Cursor.lockState = CursorLockMode.Locked;
    }
```
- **localEulerAngles**: Rotation in degrees
- **Purpose**: Initialize camera rotation

```csharp
    public void HandleRotationAndFOV(PlayerState state, Vector2 lookDelta, bool isUsingFirstPersonCamera, PlayerInputReader.GaitState gaitState, Vector3 moveDirection, bool isHandshaking, bool isWaitingForAirborneHandshakeDelay)
    {
        _activeCamera = isUsingFirstPersonCamera ? _fpVirtualCamera : _tpVirtualCamera;
        HandleFOV(gaitState == PlayerInputReader.GaitState.Sprinting, moveDirection);
        HandleRotation(lookDelta, isUsingFirstPersonCamera, state, isHandshaking, isWaitingForAirborneHandshake, moveDirection);
    }
```
- **? :**: Ternary operator for camera selection
- **Purpose**: Main camera update function

```csharp
    private void HandleRotation(Vector2 lookDelta, bool isUsingFirstPersonCamera, PlayerState state, bool isHandshaking, bool isWaitingForAirborneHandshakeDelay, Vector3 moveDirection)
    {
        if (_headAnchor == null) return;
        AccumulateInput(lookDelta);
        ClampPitch();
        if (isUsingFirstPersonCamera)
        {
            HandleFirstPersonAnchorRotation();
        }
        else
        {
            HandleThirdPersonAnchorRotation(state, isHandshaking, isWaitingForAirborneHandshakeDelay, moveDirection);
        }
    }
```
- **Purpose**: Handles camera rotation based on mode

```csharp
    private void AccumulateInput(Vector2 lookDelta)
    {
        _cameraYaw += lookDelta.x * SensitivityX;
        _cameraYaw %= 360f;
        _cameraPitch -= lookDelta.y * SensitivityY;
        _cameraPitch %= 360f;
    }
```
- **+=**: Add and assign
- **%=**: Modulo and assign (wraps around 0-360)
- **Purpose**: Accumulates mouse input into rotation

```csharp
    private void ClampPitch()
    {
        _cameraPitch = Mathf.Clamp(_cameraPitch, _minTiltY, _maxTiltY);
    }
```
- **Mathf.Clamp**: Restricts value to range
- **Purpose**: Prevents looking too far up/down

```csharp
    private void HandleFirstPersonAnchorRotation()
    {
        _cameraYaw = 0f;
        _bHeadAnchor.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
    }
```
- **Quaternion.Euler**: Creates rotation from angles
- **Purpose**: First-person camera rotation

```csharp
    private void HandleThirdPersonAnchorRotation(PlayerState state, bool isHandshaking, bool isWaitingForAirborneHandshakeDelay, Vector3 moveDirection)
    {
        if (IsDecoupledMode(state, isHandshaking, isWaitingForAirborneHandshakeDelay, moveDirection))
        {
            ApplyDecoupledRotation();
        }
        else if (!isWaitingForAirborneHandshakeDelay)
        {
            ApplyCoupledRotation();
        }
    }
```
- **Decoupled**: Camera moves independently
- **Coupled**: Camera moves with character
- **Purpose**: Third-person camera rotation modes

```csharp
    private bool IsDecoupledMode(PlayerState state, bool isHandshaking, bool isWaitingForAirborneHandshakeDelay, Vector3 moveDirection)
    {
        return state == PlayerState.Standing || 
               state == PlayerState.Fall || 
               state == PlayerState.Launch || 
               (state == PlayerState.Crouching && moveDirection == Vector3.zero) ||
               isHandshaking || 
               isWaitingForAirborneHandshakeDelay ;
    }
```
- **Purpose**: Determines when camera should be independent

```csharp
    private void ApplyDecoupledRotation()
    {
        _headAnchor.localRotation = Quaternion.Euler(_cameraPitch, _cameraYaw, 0f);
    }
```
- **Purpose**: Free camera rotation

```csharp
    private void ApplyCoupledRotation()
    {
        _cameraYaw = 0f;
        _headAnchor.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
    }
```
- **Purpose**: Camera locked to character direction

```csharp
    private void HandleFOV(bool isSprinting, Vector3 moveDirection)
    {
        if (_activeCamera != null)
        {
            float targetFOV = (isSprinting && moveDirection != Vector3.zero) ? _sprintFOV : _defaultFOV;
            _activeCamera.Lens.FieldOfView = Mathf.Lerp(
                _activeCamera.Lens.FieldOfView, 
                targetFOV, 
                Time.deltaTime * _fovTransitionSpeed
            );
        }
    }
```
- **Mathf.Lerp**: Linear interpolation (smooth transition)
- **Purpose**: Dynamic FOV when sprinting

```csharp
    public void ResetLocalYaw()
    {
        _cameraYaw = 0f;
    }
```
- **Purpose**: Resets yaw rotation

```csharp
    public void UpdateYawDuringHandshake(float yawDelta)
    {   
        _cameraYaw -= yawDelta;
        _cameraYaw = _cameraYaw % 360f;
    }
```
- **yawDelta**: How much character rotated
- **Purpose**: Keeps camera steady during character rotation

```csharp
    public void UpdateCameraView(bool isUsingFirstPersonCamera)
    {
        if (isUsingFirstPersonCamera)
        {
            _fpVirtualCamera.Priority = CAMERA_PRIORITY_HIGH;
            _tpVirtualCamera.Priority = CAMERA_PRIORITY_LOW;
        }
        else
        {
            _fpVirtualCamera.Priority = CAMERA_PRIORITY_LOW;
            _tpVirtualCamera.Priority = CAMERA_PRIORITY_HIGH;
        }
    }
```
- **Priority**: Cinemachine uses highest priority camera
- **Purpose**: Switches between camera modes

---

## 6. PlayerRotation.cs - Character Rotation

Handles character rotation and camera coupling.

```csharp
public class PlayerRotation : MonoBehaviour
{
    private const float ROTATION_SMOOTH_SPEED = 15f;
    [SerializeField] private float _FallHandshakeDuration = 0.5f;
```
- **ROTATION_SMOOTH_SPEED**: How fast rotation smooths
- **_FallHandshakeDuration**: Time to wait after landing before rotation
- **Purpose**: Rotation smoothing settings

```csharp
    private PlayerState _lastState;
    private bool _isHandshakingFromDecoupledToCoupledRotation;
    private Quaternion _handshakeTargetRotation;
    private float _FallHandshakeTimer = 0f;
    private bool _isWaitingForFallHandshakeDelay = false;
```
- **_isHandshaking**: Currently smoothing rotation
- **_handshakeTargetRotation**: Target rotation during handshake
- **_FallHandshakeTimer**: Countdown for fall handshake delay
- **Purpose**: Rotation state tracking

```csharp
    public bool IsHandshakingRotation()
    {
        return _isHandshakingFromDecoupledToCoupledRotation;
    }
    public bool IsWaitingForFallHandshakeDelay()
    {
        return _isWaitingForFallHandshakeDelay;
    }
```
- **Purpose**: Expose rotation state to other systems

```csharp
    public void HandleRotation(bool isUsingFirstPersonCamera, bool cameraChanged, PlayerCameraController cc, PlayerState state, Vector3 lookDelta, Vector3 moveDirection)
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
```
- **Purpose**: Main rotation handler

```csharp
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
```
- **transform.rotation**: Character's world rotation
- **transform.Rotate**: Rotates transform
- **Purpose**: First-person character rotation

```csharp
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
    }
```
- **Purpose**: Third-person rotation logic

```csharp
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
```
- **Purpose**: Manages rotation smoothing transitions

```csharp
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
```
- **Quaternion.Slerp**: Spherical interpolation (smooth rotation)
- **Mathf.DeltaAngle**: Shortest angle between two angles
- **Quaternion.Angle**: Angle between two rotations
- **Purpose**: Smoothly rotates character to face camera direction

```csharp
    private void HandleCoupledRotation(Vector3 lookDelta, PlayerCameraController cc)
    {
        transform.Rotate(Vector3.up * lookDelta.x * cc.SensitivityX);
    }
```
- **Purpose**: Direct rotation control

---

## 7. PlayerFootIK.cs - Inverse Kinematics for Feet

Makes feet realistically contact the ground.

```csharp
public class PlayerFootIK : MonoBehaviour
{
    private const int IK_ACTIVATION_FRAME_THRESHOLD = 10;
    private const float FOOT_RAYCAST_OFFSET = 1.0f;
```
- **IK_ACTIVATION_FRAME_THRESHOLD**: Frames before IK activates
- **FOOT_RAYCAST_OFFSET**: Height above foot to start raycast
- **Purpose**: IK timing and detection settings

```csharp
    [SerializeField] private Animator _animator;
    [SerializeField] private LayerMask _groundMask;
    [Range(0f, 1f)] [SerializeField] private float _maxFootIKWeight = 1f;
    [SerializeField] private float _footOffset = 0.11f;
    [SerializeField] private float _rayCastLengthPelvis = 1.5f;
    [SerializeField] private float _speedThresholdForFullSwing = 0.5f;
    [SerializeField] private float _weightSmoothingSpeed = 12f;
```
- **[Range(0f, 1f)]**: Creates slider in Unity editor
- **_maxFootIKWeight**: Maximum IK influence (0-1)
- **_footOffset**: Height above ground for foot placement
- **_rayCastLengthPelvis**: How far to check for ground
- **_speedThresholdForFullSwing**: Foot speed for full swing
- **_weightSmoothingSpeed**: How fast IK weight changes
- **Purpose**: IK strength and detection settings

```csharp
    [SerializeField] private float _pelvisPullDownThreshold = 0.5f;
    [SerializeField] private float _pelvisPullDownSpeed = 6f;
    [SerializeField] private float _footRotationSpeed = 15f;
```
- **_pelvisPullDownThreshold**: When to lower pelvis
- **_pelvisPullDownSpeed**: How fast pelvis lowers
- **_footRotationSpeed**: How fast feet rotate to slopes
- **Purpose**: Pelvis and foot rotation settings

```csharp
    public float _lastPelvisOffset;
    private float _currentStateGate;
    private int _ikActivationFrameCounter;
    private Quaternion _currentLeftFootRot = Quaternion.identity;
    private Quaternion _currentRightFootRot = Quaternion.identity;
    private PlayerState _playerState;
    private Vector3 _lastLeftFootPos = Vector3.zero;
    private Vector3 _lastRightFootPos = Vector3.zero;
    private float _currentLeftIKWeight = 0f;
    private float _currentRightIKWeight = 0f;
    private Vector3 _leftFootPos = Vector3.zero;
    private Vector3 _rightFootPos = Vector3.zero;
```
- **_lastPelvisOffset**: Previous pelvis offset for smoothing
- **_currentStateGate**: Whether IK should be active (0-1)
- **_ikActivationFrameCounter**: Frames in current state
- **Quaternion.identity**: No rotation (default)
- **_currentLeftFootRot**: Current left foot rotation
- **_lastLeftFootPos**: Previous frame foot position
- **_currentLeftIKWeight**: Current IK influence (0-1)
- **Purpose**: IK state tracking

```csharp
    public void SetGroundMask(LayerMask groundMask) => _groundMask = groundMask;
    public void SetState(PlayerState state) => _playerState = state;
```
- **=>**: Expression-bodied method (shorthand)
- **Purpose**: Configuration methods

```csharp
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
```
- **LayerMask.GetMask**: Creates layer mask from layer names
- **Purpose**: Initialization

```csharp
    private void OnAnimatorIK(int layerIndex)
    {
        if (_animator == null) return;
        Vector3 bodyRotation = _animator.bodyRotation.eulerAngles;
        _animator.bodyRotation = Quaternion.Euler(bodyRotation.x, bodyRotation.y + 180f, bodyRotation.z);
        UpdateStateGate();
        UpdatePerFootIKWeights();
        if (ShouldDisableIK())
        {
            ResetPelvisOffset();
            return;
        }
```
- **OnAnimatorIK**: Unity callback for IK calculations
- **bodyRotation**: Animator body rotation
- **+ 180f**: Fixes orientation mismatch
- **Purpose**: Main IK update

```csharp
        Vector3 leftIkPos = _animator.GetIKPosition(AvatarIKGoal.LeftFoot);
        Vector3 rightIkPos = _animator.GetIKPosition(AvatarIKGoal.RightFoot);
        _leftFootPos = rightIkPos;
        _rightFootPos = leftIkPos;
```
- **GetIKPosition**: Gets current IK target position
- **AvatarIKGoal.LeftFoot**: Left foot IK goal
- **Swapped positions**: Fixes left/right mismatch
- **Purpose**: Get foot IK positions

```csharp
        bool leftHit = Physics.Raycast(_leftFootPos + Vector3.up * FOOT_RAYCAST_OFFSET, Vector3.down, out RaycastHit leftHitInfo, _rayCastLengthPelvis + FOOT_RAYCAST_OFFSET, _groundMask);
        bool rightHit = Physics.Raycast(_rightFootPos + Vector3.up * FOOT_RAYCAST_OFFSET, Vector3.down, out RaycastHit rightHitInfo, _rayCastLengthPelvis + FOOT_RAYCAST_OFFSET, _groundMask);
```
- **Raycast**: Shoots line to detect ground
- **out RaycastHit**: Outputs hit information
- **Purpose**: Detect ground under each foot

```csharp
        float pelvisOffset = CalculatePelvisOffset(leftHit, leftHitInfo, rightHit, rightHitInfo);
        ApplyPelvisOffset(pelvisOffset);
```
- **Purpose**: Adjust pelvis height for ground contact

```csharp
        if (leftHit)
        {
            ProcessFoot(AvatarIKGoal.LeftFoot, leftHitInfo, ref _currentLeftFootRot);
        }
        if (rightHit)
        {
            ProcessFoot(AvatarIKGoal.RightFoot, rightHitInfo, ref _currentRightFootRot);
        }
    }
```
- **ref**: Pass by reference (can modify original)
- **Purpose**: Apply IK to each foot

```csharp
    private void UpdateStateGate()
    {
        float targetGate = CalculateTargetStateGate();
        _currentStateGate = Mathf.Lerp(_currentStateGate, targetGate, Time.deltaTime * 10f);
    }
```
- **Purpose**: Smoothly enable/disable IK based on state

```csharp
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
```
- **Purpose**: Calculate if IK should be active

```csharp
    private void UpdatePerFootIKWeights()
    {
        Transform leftFootBone = _animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        Transform rightFootBone = _animator.GetBoneTransform(HumanBodyBones.RightFoot);
        float leftSpeed = (leftFootBone.position - _lastLeftFootPos).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        float rightSpeed = (rightFootBone.position - _lastRightFootPos).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        float leftTargetWeight = 1f - Mathf.Clamp01(leftSpeed / _speedThresholdForFullSwing);
        float rightTargetWeight = 1f - Mathf.Clamp01(rightSpeed / _speedThresholdForFullSwing);
        _currentLeftIKWeight = Mathf.Lerp(_currentLeftIKWeight, leftTargetWeight, Time.deltaTime * _weightSmoothingSpeed);
        _currentRightIKWeight = Mathf.Lerp(_currentRightIKWeight, rightTargetWeight, Time.deltaTime * _weightSmoothingSpeed);
        float finalLeftWeight = _currentLeftIKWeight * _currentStateGate;
        float finalRightWeight = _currentRightIKWeight * _currentStateGate;
        _animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, finalLeftWeight);
        _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, finalLeftWeight);
        _animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, finalRightWeight);
        _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, finalRightWeight);
        _lastLeftFootPos = leftFootBone.position;
        _lastRightFootPos = rightFootBone.position;
    }
```
- **Foot speed**: How fast foot is moving
- **IK weight**: Higher when foot is planted, lower when swinging
- **SetIKPositionWeight**: Sets position IK influence
- **SetIKRotationWeight**: Sets rotation IK influence
- **Purpose**: Dynamic IK weighting based on foot movement

```csharp
    private bool ShouldDisableIK()
    {
        return _playerState == PlayerState.Fall || 
               _playerState == PlayerState.Launch ||
               _playerState == PlayerState.Impact;
    }
```
- **Purpose**: Disable IK during jump states

```csharp
    private void ResetPelvisOffset()
    {
        _lastPelvisOffset = Mathf.Lerp(_lastPelvisOffset, 0f, Time.deltaTime * _pelvisPullDownSpeed);
        _animator.bodyPosition += Vector3.down * _lastPelvisOffset;
    }
```
- **Purpose**: Gradually reset pelvis to normal position

```csharp
    private float CalculatePelvisOffset(bool leftHit, RaycastHit leftHitInfo, bool rightHit, RaycastHit rightHitInfo)
    {
        float leftReachNeeded = leftHit ? CalculateFootReach(_leftFootPos, leftHitInfo) : 0f;
        float rightReachNeeded = rightHit ? CalculateFootReach(_rightFootPos, rightHitInfo) : 0f;
        float minDistanceNeeded = Mathf.Min(leftReachNeeded, rightReachNeeded);
        float clampedOffset = Mathf.Max(0f, minDistanceNeeded);
        return Mathf.Lerp(_lastPelvisOffset, clampedOffset, Time.deltaTime * _pelvisPullDownSpeed);
    }
```
- **CalculateFootReach**: How far foot needs to reach
- **Mathf.Min**: Smaller value (conservative)
- **Mathf.Max**: Larger value (no negative)
- **Purpose**: Calculate pelvis height adjustment

```csharp
    private float CalculateFootReach(Vector3 footPos, RaycastHit hit)
    {
        if ((footPos.y - hit.point.y) <= _pelvisPullDownThreshold)
        {
            return (footPos.y - _footOffset) - hit.point.y;
        }
        return 0f;
    }
```
- **Purpose**: Calculate individual foot reach

```csharp
    private void ApplyPelvisOffset(float pelvisOffset)
    {
        _lastPelvisOffset = pelvisOffset;
        _animator.bodyPosition += Vector3.down * _lastPelvisOffset;
    }
```
- **Purpose**: Apply pelvis height adjustment

```csharp
    private void ProcessFoot(AvatarIKGoal footGoal, RaycastHit hit, ref Quaternion currentStoredRot)
    {
        SetFootPosition(footGoal, hit);
        SetFootRotationSmooth(footGoal, hit, ref currentStoredRot);
    }
```
- **Purpose**: Process individual foot IK

```csharp
    private void SetFootPosition(AvatarIKGoal footGoal, RaycastHit hit)
    {
        _animator.SetIKPosition(footGoal, hit.point + Vector3.up * _footOffset);
    }
```
- **SetIKPosition**: Sets foot IK target position
- **Purpose**: Position foot on ground

```csharp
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
```
- **GetIKRotation**: Gets current foot rotation
- **Vector3.back**: Backward direction
- **ProjectOnPlane**: Projects onto surface
- **Quaternion.LookRotation**: Creates rotation from direction
- **Purpose**: Rotate foot to match ground slope

---

## 8. PlayerHeadIK.cs - Head Looking

Makes character head look toward camera direction.

```csharp
public class PlayerHeadIK : MonoBehaviour
{
    [Range(0f, 1f)] [SerializeField] private float _maxHeadIKWeight = 1f;
    [SerializeField] private float _lookDistance = 5f;
    [SerializeField] private float _smoothingSpeed = 15f;
    [SerializeField] private float _maxPitch = 45f;
    [SerializeField] private float _minPitch = -45f;
```
- **_maxHeadIKWeight**: Maximum head IK influence
- **_lookDistance**: How far to look
- **_smoothingSpeed**: How fast look smooths
- **_max/minPitch**: Up/down look limits
- **Purpose**: Head IK settings

```csharp
    [Range(0f, 1f)] [SerializeField] private float _bodyWeight = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float _headWeight = 1f;
    [Range(0f, 1f)] [SerializeField] private float _eyesWeight = 1f;
```
- **_bodyWeight**: How much body rotates
- **_headWeight**: How much head rotates
- **_eyesWeight**: How much eyes rotate
- **Purpose**: IK influence distribution

```csharp
    private Transform _headBone;
    private Vector3 _smoothedLookPosition;
    private float _currentIKWeight;
    private PlayerState _playerState;
    private Transform _headAnchor;
```
- **_headBone**: Head bone transform
- **_smoothedLookPosition**: Current look target
- **_currentIKWeight**: Current IK influence
- **Purpose**: Head IK state

```csharp
    public void SetState(PlayerState state)
    {
        _playerState = state;
    }
    public void SetHeadAnchor(Transform headAnchor)
    {
        _headAnchor = headAnchor;
    }
```
- **Purpose**: Configuration methods

```csharp
    private void Start()
    {
        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }
        if (_animator != null)
        {
            _headBone = _animator.GetBoneTransform(HumanBodyBones.Head);
        }
        _smoothedLookPosition = Vector3.zero;
    }
```
- **Purpose**: Initialization

```csharp
    private void OnAnimatorIK(int layerIndex)
    {
        if (_animator == null || _headAnchor == null) return;
        UpdateIKWeights();
        if (ShouldDisableIK())
        {
            ResetHeadIK();
            return;
        }
        if (_headBone == null) return;
        Vector3 lookTarget = CalculateLookTarget();
        _smoothedLookPosition = Vector3.Lerp(_smoothedLookPosition, lookTarget, Time.deltaTime * _smoothingSpeed);
        _animator.SetLookAtWeight(_currentIKWeight, _bodyWeight, _headWeight, _eyesWeight);
        _animator.SetLookAtPosition(_smoothedLookPosition);
    }
```
- **SetLookAtWeight**: Sets look IK influence
- **SetLookAtPosition**: Sets look target position
- **Purpose**: Main head IK update

```csharp
    private void UpdateIKWeights()
    {
        float targetWeight = CalculateTargetIKWeight();
        _currentIKWeight = Mathf.Lerp(_currentIKWeight, targetWeight, Time.deltaTime * 10f);
    }
```
- **Purpose**: Smooth IK weight changes

```csharp
    private float CalculateTargetIKWeight()
    {
        if (_playerState == PlayerState.Standing || 
            _playerState == PlayerState.Walking || 
            _playerState == PlayerState.Running ||
            _playerState == PlayerState.Crouching)
        {
            return _maxHeadIKWeight;
        }
        return 0f;
    }
```
- **Purpose**: Calculate target IK weight based on state

```csharp
    private bool ShouldDisableIK()
    {
        return _playerState == PlayerState.Fall || 
               _playerState == PlayerState.Launch ||
               _playerState == PlayerState.Sprinting ;
    }
```
- **Purpose**: Disable IK during certain states

```csharp
    private void ResetHeadIK()
    {
        _animator.SetLookAtWeight(0f);
    }
```
- **Purpose**: Disable head IK

```csharp
    private Vector3 CalculateLookTarget()
    {
        Transform headAnchor = _headAnchor;
        if (headAnchor == null || _headBone == null) return _headBone.position + _headBone.forward * _lookDistance;
        Vector3 lookDirection = headAnchor.forward;
        Vector3 localLookDir = _headBone.InverseTransformDirection(lookDirection);
        float pitch = Mathf.Asin(localLookDir.y) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(pitch, _minPitch, _maxPitch);
        Quaternion clampedRotation = Quaternion.Euler(pitch, 0f, 0f);
        Vector3 clampedLookDir = _headBone.TransformDirection(clampedRotation * Vector3.back);
        return _headBone.position + clampedLookDir * _lookDistance;
    }
```
- **InverseTransformDirection**: World to local space
- **Mathf.Asin**: Arcsine (angle from vertical)
- **Mathf.Rad2Deg**: Radians to degrees
- **TransformDirection**: Local to world space
- **Purpose**: Calculate look target with pitch limits

---

## 9. RenameFBXClips.cs - Editor Tool

Unity Editor tool for renaming animation clips in FBX files.

```csharp
public class RenameFBXClips : EditorWindow
{
    [MenuItem("Tools/Rename FBX Clips to File Name")]
    public static void RenameClips()
```
- **[MenuItem]**: Adds menu item to Unity Editor
- **static**: Function belongs to class, not instance
- **Purpose**: Editor tool entry point

```csharp
        Object[] selectedObjects = Selection.GetFiltered<Object>(SelectionMode.DeepAssets);
        int changedCount = 0;
```
- **Selection.GetFiltered**: Gets selected objects with specific filter
- **SelectionMode.DeepAssets**: Includes all nested assets
- **Purpose**: Get selected FBX files

```csharp
        foreach (Object obj in selectedObjects)
        {
            string assetPath = AssetDatabase.GetAssetPath(obj);
            
            // Check if the asset is an FBX file
            if (string.IsNullOrEmpty(assetPath) || !assetPath.ToLower().EndsWith(".fbx"))
                continue;
```
- **foreach**: Loops through selected objects
- **AssetDatabase.GetAssetPath**: Gets file path in project
- **EndsWith**: Checks file extension
- **Purpose**: Process only FBX files

```csharp
            // Load all sub-assets inside the FBX (including the animation clips)
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            string fileName = Path.GetFileNameWithoutExtension(assetPath);

            ModelImporter modelImporter = AssetImporter.GetAtPath(assetPath) as ModelImporter;
            if (modelImporter == null) continue;
```
- **LoadAllAssetsAtPath**: Loads all assets in FBX file
- **GetFileNameWithoutExtension**: Gets filename without extension
- **ModelImporter**: Unity's FBX import settings
- **Purpose**: Access FBX import settings

```csharp
            // Get the current clip animations setup
            ModelImporterClipAnimation[] clipAnimations = modelImporter.clipAnimations;

            // If the clips array is empty, populate it from the default take
            if (clipAnimations.Length == 0)
            {
                clipAnimations = modelImporter.defaultClipAnimations;
            }
```
- **clipAnimations**: Array of animation clips in FBX
- **defaultClipAnimations**: Default clip from FBX
- **Purpose**: Get animation clips

```csharp
            bool modified = false;
            foreach (var clip in clipAnimations)
            {
                // Target only the default "Unreal Take" name
                if (clip.name == "Unreal Take")
                {
                    clip.name = fileName;
                    modified = true;
                }
            }
```
- **Unreal Take**: Default clip name from Unreal Engine exports
- **clip.name**: Animation clip name
- **Purpose**: Rename default clip to filename

```csharp
            if (modified)
            {
                // Apply changes and reimport the asset
                modelImporter.clipAnimations = clipAnimations;
                modelImporter.SaveAndReimport();
                changedCount++;
            }
        }

        Debug.Log($"Successfully renamed clips in {changedCount} FBX files.");
    }
}
```
- **SaveAndReimport**: Saves changes and reimports FBX
- **Purpose**: Apply changes and report results

---

## Common Unity Concepts Explained

### Vectors
- **Vector2**: 2D coordinates (x, y) - used for 2D input
- **Vector3**: 3D coordinates (x, y, z) - used for 3D positions
- **Vector3.zero**: (0, 0, 0) - origin
- **Vector3.up**: (0, 1, 0) - upward direction
- **Vector3.forward**: (0, 0, 1) - forward direction
- **Vector3.right**: (1, 0, 0) - right direction

### Quaternions
- **Quaternion**: Way to represent rotations in 3D
- **Quaternion.identity**: No rotation
- **Quaternion.Euler**: Create rotation from angles
- **Quaternion.Slerp**: Smooth rotation between two rotations

### Transforms
- **Transform**: Component with position, rotation, scale
- **transform.position**: World position
- **transform.rotation**: World rotation
- **transform.localRotation**: Local rotation (relative to parent)
- **transform.forward**: Forward direction in world space

### Time
- **Time.deltaTime**: Time since last frame (seconds)
- **Time.timeScale**: Game speed multiplier

### Physics
- **Raycast**: Shoot invisible line to detect objects
- **CheckSphere**: Check if sphere overlaps colliders
- **Rigidbody**: Physics component (not used here, CharacterController instead)
- **CharacterController**: Specialized controller for characters

### Animation
- **Animator**: Controls character animations
- **AnimationClip**: Individual animation
- **AvatarIKGoal**: IK targets (LeftFoot, RightFoot, Head, etc.)
- **Blend Tree**: Blends between animations based on parameters

### Input
- **InputAction**: Modern Unity input system
- **Keyboard.current**: Keyboard access
- **Mouse.current**: Mouse access
- **.isPressed**: Currently held down
- **.wasPressedThisFrame**: Just pressed this frame

### Math Functions
- **Mathf.Clamp**: Restrict value to range
- **Mathf.Lerp**: Linear interpolation (smooth transition)
- **Mathf.Clamp01**: Clamp between 0 and 1
- **Mathf.Sqrt**: Square root
- **Mathf.Abs**: Absolute value
- **Vector3.Dot**: Dot product (measures alignment)
- **Vector3.Angle**: Angle between vectors

---

## How to Explain Any Line of Code

When your faculty points to a line, follow this approach:

### 1. Identify the Type
- **Variable declaration**: `private float _speed = 5f;`
  - "This declares a variable named _speed that stores a decimal number, with default value 5"

- **Function call**: `HandleMovement(input);`
  - "This calls a function named HandleMovement and passes the input data to it"

- **Conditional**: `if (isGrounded) { ... }`
  - "This checks if the character is on the ground, and if true, runs the code inside"

- **Assignment**: `_speed = 10f;`
  - "This sets the _speed variable to 10"

### 2. Explain the Purpose
- What does this line accomplish?
- Why is it needed?
- What would happen without it?

### 3. Explain the Context
- What system does this belong to?
- When does this line run?
- What data does it use/produce?

### 4. Use Analogies
- **Variables**: Like labeled boxes that hold values
- **Functions**: Like recipes that take ingredients and produce results
- **Conditionals**: Like traffic lights that direct flow
- **Loops**: Like repeating a task multiple times

---

## Summary for Faculty Presentation

### Project Overview
"TheWoods is a Unity 3D game project featuring a sophisticated player character controller. The system uses multiple specialized components working together: input handling, physics-based movement, state machine animation, camera control, and inverse kinematics for realistic character motion."

### Technical Architecture
"The project follows a modular architecture with PlayerMasterScript as the central coordinator. It manages communication between specialized systems: PlayerInputReader for input, PlayerMovement for physics, PlayerAnimationController for animations, PlayerCameraController for camera, and three IK systems (Foot, Head, Body) for procedural animation."

### Key Features
"Features include multiple movement states (walk, run, crouch, jump, fall), first/third-person camera switching, dynamic animation blending, realistic foot placement on uneven terrain, head tracking toward camera direction, and smooth camera-character rotation coupling."

### Code Quality
"The code demonstrates professional practices: proper separation of concerns, efficient state management, optimized parameter hashing for animations, physics-based movement with root motion integration, and comprehensive IK systems for realistic character interaction with the environment."

---

## Quick Reference Card

### Common Symbols
- `=` : Assignment (set value)
- `==` : Comparison (check equality)
- `!=` : Not equal
- `&&` : Logical AND
- `||` : Logical OR
- `!` : Logical NOT
- `+=` : Add and assign
- `-=` : Subtract and assign
- `++` : Increment (add 1)
- `--` : Decrement (subtract 1)
- `? :` : Ternary (if/else shorthand)
- `=>` : Lambda/expression body

### Common Types
- `int` : Whole number
- `float` : Decimal number
- `bool` : true/false
- `string` : Text
- `Vector2` : 2D position
- `Vector3` : 3D position
- `Quaternion` : Rotation
- `Transform` : Position/rotation/scale

### Common Unity Functions
- `Start()` : Runs once at start
- `Update()` : Runs every frame
- `OnAnimatorIK()` : Runs during IK calculation
- `GetComponent<T>()` : Get component of type T
- `Mathf.Lerp()` : Smooth interpolation
- `Vector3.Distance()` : Distance between points
- `Quaternion.Euler()` : Rotation from angles

---

This documentation should enable your project partners to explain any line of code when asked by faculty. The key is understanding the pattern: identify the code element, explain its purpose, describe its context, and relate it to the overall system.