using UnityEngine;

public class PlayerRotation : MonoBehaviour
{
    #region Constants
    private const float ROTATION_SMOOTH_SPEED = 15f;
    #endregion

    #region Serialized Fields
    [SerializeField] private float _FallHandshakeDuration = 0.5f;
    #endregion

    #region Private Fields
    private PlayerState _lastState;
    private bool _isHandshakingFromDecoupledToCoupledRotation;
    private Quaternion _handshakeTargetRotation;
    private float _FallHandshakeTimer = 0f;
    private bool _isWaitingForFallHandshakeDelay = false;
    #endregion

    #region Public Methods
    public bool IsHandshakingRotation()
    {
        return _isHandshakingFromDecoupledToCoupledRotation;
    }

    public bool IsWaitingForFallHandshakeDelay()
    {
        return _isWaitingForFallHandshakeDelay;
    }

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
    #endregion

    #region Private Methods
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
}
