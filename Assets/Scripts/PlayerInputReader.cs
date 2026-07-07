    using UnityEngine;
    using UnityEngine.InputSystem;

    public class PlayerInputReader : MonoBehaviour
    {
        
        [SerializeField] private InputAction _moveAction;
        [SerializeField] private InputAction _jumpAction;
        [SerializeField] private float _mouseSensitivity = 15f;

        private Vector2 _mouseInput;
        private Vector2 _lookDelta;
        private bool _isSprinting;
        private bool _jumpRequested;
        private bool _isCrouching;
        private bool _isUsingFirstPersonCamera = true;
        private bool _shouldChangeCamera;
        private Vector3 _moveDirection;
        private Vector2 _moveInput;
        public struct PlayerInputData
        {
            public Vector3 moveDirection;
            public Vector2 lookDelta;
            public Vector2 moveInput;
            public bool isSprinting;
            public bool isCrouching;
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
        {   
            _moveInput = _moveAction.ReadValue<Vector2>();
            Vector3 localMove = new Vector3(_moveInput.x, 0f, _moveInput.y).normalized;
            _moveDirection = (transform.forward * localMove.z) + (transform.right * localMove.x);

            _isSprinting = Keyboard.current.leftShiftKey.isPressed;
            _jumpRequested = _jumpAction.WasPressedThisFrame();
            
            if (Keyboard.current.vKey.wasPressedThisFrame)
            {
                _isUsingFirstPersonCamera = !_isUsingFirstPersonCamera;
                _shouldChangeCamera = true;
            }
            if (Keyboard.current.cKey.wasPressedThisFrame)
            {
                _isCrouching = !_isCrouching;
            } 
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
            PlayerInputData data = new PlayerInputData();
            data.moveDirection = _moveDirection;
            data.lookDelta = _lookDelta;
            data.moveInput = _moveInput;
            data.isSprinting = _isSprinting;
            data.isCrouching = _isCrouching;
            data.jumpRequested = _jumpRequested;
            data.isUsingFirstPersonCamera = _isUsingFirstPersonCamera;
            data.shouldChangeCamera = _shouldChangeCamera;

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
