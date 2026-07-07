using UnityEngine;
using Unity.Cinemachine; 

public class PlayerCameraController : MonoBehaviour
{
    [Header("Camera Priority")]
    private const int CAMERA_PRIORITY_HIGH = 15;
    private const int CAMERA_PRIORITY_LOW = 10;

    [Header("Cinemachine Camera References")]
    [SerializeField] private CinemachineCamera _fpVirtualCamera;
    [SerializeField] private CinemachineCamera _tpVirtualCamera;

    [Header("Tracking Target Rig")]
    [SerializeField] private Transform _headAnchor; 
    [SerializeField] private Transform _bHeadAnchor;

    [Header("Look Settings")]
    [SerializeField] private float _sensitivityX = 0.15f;
    [SerializeField] private float _sensitivityY = 0.15f;
    [SerializeField] private float _minTiltY = -35f;
    [SerializeField] private float _maxTiltY = 35f;

    [Header("Dynamic FOV Settings")]
    [SerializeField] private float _defaultFOV = 60f;
    [SerializeField] private float _sprintFOV = 75f;
    [SerializeField] private float _fovTransitionSpeed = 6f;

    private CinemachineCamera _activeCamera;
    private float _cameraYaw;
    private float _cameraPitch;

    // Public getters to expose look properties
    public float CameraYaw => _cameraYaw;
    public float CameraPitch => _cameraPitch;
    public float SensitivityX => _sensitivityX;
    public Transform HeadAnchor => _headAnchor;

    public bool WasUsingFirstPersonCamera;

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

    /// <summary>
    /// Handles camera rotation and dynamic FOV adjustments based on player state and input.
    /// </summary>
    public void HandleRotationAndFOV(PlayerState state, Vector2 lookDelta, bool isUsingFirstPersonCamera, bool isSprinting, Vector3 moveDirection, bool isHandshaking, bool isWaitingForAirborneHandshakeDelay)
    {
        _activeCamera = isUsingFirstPersonCamera ? _fpVirtualCamera : _tpVirtualCamera;
        // 1: Update camera FOV based on sprinting and movement
        HandleFOV(isSprinting, moveDirection);

        // 2: Update camera rotation based on input
        HandleRotation(lookDelta, isUsingFirstPersonCamera, state, isHandshaking, isWaitingForAirborneHandshakeDelay);
        
    }

    private void HandleRotation(Vector2 lookDelta, bool isUsingFirstPersonCamera, PlayerState state, bool isHandshaking, bool isWaitingForAirborneHandshakeDelay)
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
            HandleThirdPersonAnchorRotation(state, isHandshaking, isWaitingForAirborneHandshakeDelay);
        }
    }

    private void AccumulateInput(Vector2 lookDelta)
    {
        _cameraYaw += lookDelta.x * _sensitivityX;
        _cameraYaw %= 360f;

        _cameraPitch -= lookDelta.y * _sensitivityY; 
        _cameraPitch %= 360f;
    }

    private void ClampPitch()
    {
        _cameraPitch = Mathf.Clamp(_cameraPitch, _minTiltY, _maxTiltY);
    }

    private void HandleFirstPersonAnchorRotation()
    {
        _cameraYaw = 0f;
        _bHeadAnchor.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
    }

    private void HandleThirdPersonAnchorRotation(PlayerState state, bool isHandshaking, bool isWaitingForAirborneHandshakeDelay)
    {
        if (IsDecoupledMode(state, isHandshaking, isWaitingForAirborneHandshakeDelay))
        {
            ApplyDecoupledRotation();
        }
        else if (!isWaitingForAirborneHandshakeDelay)
        {
            ApplyCoupledRotation();
        }
    }

    private bool IsDecoupledMode(PlayerState state, bool isHandshaking, bool isWaitingForAirborneHandshakeDelay)
    {
        return state == PlayerState.Standing || 
               state == PlayerState.Airborne || 
               state == PlayerState.Jumping || 
               isHandshaking || 
               isWaitingForAirborneHandshakeDelay;
    }

    private void ApplyDecoupledRotation()
    {
        _headAnchor.localRotation = Quaternion.Euler(_cameraPitch, _cameraYaw, 0f);
    }

    private void ApplyCoupledRotation()
    {
        _cameraYaw = 0f;
        _headAnchor.localRotation = Quaternion.Euler(_cameraPitch, 0f, 0f);
    }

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

    /// <summary>
    /// Explicitly called by PlayerMovement the exact frame the body snaps 
    /// to face the camera direction.
    /// </summary>
    public void ResetLocalYaw()
    {
        _cameraYaw = 0f;
    }

    /// <summary>
    /// Reduces the camera's local yaw tracking by the exact amount the player capsule rotated.
    /// Keeps the camera visually still in the world during the handshake transition.
    /// </summary>
    public void UpdateYawDuringHandshake(float yawDelta)
    {   
        _cameraYaw -= yawDelta;
        _cameraYaw = _cameraYaw % 360f; // Maintain clean 0-360 wrapping
        //This function just updates the yaw, the actual rotation of head anchor during handshake works in the HandleRotationAndFOV function above.
    }

    /// <summary>
    /// Updates camera priority based on the active camera mode (first-person or third-person).
    /// </summary>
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
    
}
