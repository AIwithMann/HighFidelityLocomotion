    using UnityEngine;
    using UnityEngine.InputSystem;

    public class PlayerInputReader : MonoBehaviour
    {
        
        [SerializeField] private InputAction _moveAction;
        [SerializeField] private InputAction _jumpAction;
        [SerializeField] private float _mouseSensitivity = 15f;
        [SerializeField] private float _gaitStateChangeTimerLimit = 0.12f;
        

        private Vector2 _mouseInput;
        private Vector2 _lookDelta;
        private bool _isSprinting;
        private bool _jumpRequested;
        private bool _isCrouching;
        private bool _isUsingFirstPersonCamera = true;
        private bool _shouldChangeCamera;
        private Vector3 _moveDirection;
        private Vector2 _moveInput;
        private GaitState _gaitState;
        
        public enum GaitState
        {
            Standing,
            Crouching,
            Walking,
            Running,
            Sprinting
        }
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

        /// <summary>
        /// Reads input from keyboard and mouse and updates internal input state.
        /// </summary>
        public void ReadInput()
        {   // Move Input Management
            _moveInput = _moveAction.ReadValue<Vector2>();
            Vector3 localMove = new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;
            _moveDirection = (transform.forward * localMove.z) + (transform.right * localMove.x);
            
            // Additional Input Management
            bool _runRequested = Keyboard.current.leftShiftKey.isPressed;
            if(Keyboard.current.cKey.wasPressedThisFrame) { _isCrouching = !_isCrouching; }
            
            // Changing Buffered Gait State
            if (_isCrouching){_gaitState = GaitState.Crouching;}
            else if(_runRequested && _moveDirection != Vector3.zero){_gaitState = GaitState.Running;}
            else if(_moveDirection == Vector3.zero){_gaitState = GaitState.Standing;}
            else if(_moveDirection != Vector3.zero){_gaitState = GaitState.Walking;}

            _jumpRequested = _jumpAction.WasPressedThisFrame();
            
            if (Keyboard.current.vKey.wasPressedThisFrame)
            {
                _isUsingFirstPersonCamera = !_isUsingFirstPersonCamera;
                _shouldChangeCamera = true;
            }
            // if (Keyboard.current.cKey.wasPressedThisFrame)
            // {
            //     _isCrouching = !_isCrouching;
            // } 
            if(Mouse.current != null)
            {
                _mouseInput = Mouse.current.delta.ReadValue();
                _lookDelta = _mouseInput * _mouseSensitivity * Time.deltaTime;
            }
        }

        /// <summary>
        /// Returns the current input state as a struct.
        /// </summary>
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
            

        /// <summary>
        /// Resets temporary one-frame state flags like jumpRequested and shouldChangeCamera.
        /// </summary>
        public void ResetTemporaryStates(PlayerState playerState)
        {
            _shouldChangeCamera = false;
            if(_jumpRequested && playerState == PlayerState.Airborne)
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
