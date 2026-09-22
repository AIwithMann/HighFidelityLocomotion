using UnityEngine;

public class PlayerHeadIK : MonoBehaviour 
{
    #region Serialized Fields
    [Header("References")]
    [SerializeField] private Animator _animator;

    [Header("IK Settings")]
    [Range(0f, 1f)] [SerializeField] private float _maxHeadIKWeight = 1f;
    [SerializeField] private float _lookDistance = 5f;
    [SerializeField] private float _smoothingSpeed = 15f;

    [Header("Look Limits")]
    [SerializeField] private float _maxYaw = 70f;
    [SerializeField] private float _minYaw = -70f;
    [SerializeField] private float _maxPitch = 35f;
    [SerializeField] private float _minPitch = -20f;

    [Header("Body Influence")]
    [Range(0f, 1f)] [SerializeField] private float _bodyWeight = 0.15f;
    [Range(0f, 1f)] [SerializeField] private float _headWeight = 1f;
    [Range(0f, 1f)] [SerializeField] private float _eyesWeight = 1f;
    #endregion

    #region Private Fields
    private Transform _headBone;
    private Transform _headAnchor;
    private Vector3 _smoothedLookPosition;
    private float _currentIKWeight;
    private PlayerState _playerState;
    #endregion

    #region Public Methods
    public void SetState(PlayerState state) 
    {
        _playerState = state;
    }

    public void SetHeadAnchor(Transform headAnchor) 
    {
        _headAnchor = headAnchor;
    }

    public Vector3 GetSmoothedLookPosition() 
    {
        return _smoothedLookPosition;
    }
    #endregion

    #region Unity Lifecycle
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

        if (_headBone != null) 
        {
            _smoothedLookPosition = _headBone.position + transform.forward * _lookDistance;
        }
    }

    private void OnAnimatorIK(int layerIndex) 
    {
        if (_animator == null || _headBone == null) return;

        UpdateIKWeight();

        if (ShouldDisableIK()) 
        {
            ResetHeadIK();
            return;
        }

        Vector3 lookTarget = CalculateLookTarget();
        _smoothedLookPosition = Vector3.Lerp(
            _smoothedLookPosition, 
            lookTarget, 
            Time.deltaTime * _smoothingSpeed
        );

        _animator.SetLookAtWeight(_currentIKWeight, _bodyWeight, _headWeight, _eyesWeight);
        _animator.SetLookAtPosition(_smoothedLookPosition);
    }
    #endregion

    #region IK Weight
    private void UpdateIKWeight() 
    {
        float targetWeight = CalculateTargetIKWeight();
        _currentIKWeight = Mathf.Lerp(_currentIKWeight, targetWeight, Time.deltaTime * 10f);
    }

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

    private bool ShouldDisableIK() 
    {
        return _playerState == PlayerState.Fall || 
               _playerState == PlayerState.Launch || 
               _playerState == PlayerState.Sprinting;
    }

    private void ResetHeadIK() 
    {
        _animator.SetLookAtWeight(0f);
    }
    #endregion

    #region Look Target
    private Vector3 CalculateLookTarget() 
    {
        /*
         * IMPORTANT:
         * The head anchor already gives us a WORLD-SPACE direction.
         * Therefore we do not convert it through the head bone and we do not use Vector3.back.
         * The 180° MeshVisual correction is irrelevant here.
         */
        Vector3 lookDirection = _headAnchor.forward;

        /*
         * Use the character's actual world-space forward as the reference frame for yaw.
         */
        Vector3 characterForward = transform.forward;
        Vector3 flatLookDirection = Vector3.ProjectOnPlane(lookDirection, Vector3.up).normalized;
        Vector3 flatCharacterForward = Vector3.ProjectOnPlane(characterForward, Vector3.up).normalized;

        if (flatLookDirection.sqrMagnitude < 0.001f) 
        {
            flatLookDirection = flatCharacterForward;
        }

        /*
         * Calculate horizontal angle between character forward and camera/look direction.
         */
        float yaw = Vector3.SignedAngle(flatCharacterForward, flatLookDirection, Vector3.up);
        yaw = Mathf.Clamp(yaw, _minYaw, _maxYaw);

        /*
         * Calculate pitch directly from the world-space look direction instead of using head-local coordinates.
         */
        float pitch = Mathf.Asin(Mathf.Clamp(lookDirection.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(pitch, _minPitch, _maxPitch);

        /*
         * Reconstruct the final direction from the character's forward direction.
         * This is completely independent of the 180° MeshVisual rotation.
         */
        Quaternion yawRotation = Quaternion.AngleAxis(yaw, Vector3.up);
        Vector3 yawedForward = yawRotation * flatCharacterForward;
        Vector3 finalDirection = Quaternion.AngleAxis(-pitch, Vector3.Cross(Vector3.up, yawedForward).normalized) * yawedForward;

        return _headBone.position + finalDirection.normalized * _lookDistance;
    }
    #endregion

    #region Debugging
    private void OnDrawGizmos() 
    {
        if (!Application.isPlaying || _headBone == null) 
        {
            return;
        }

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(_smoothedLookPosition, 0.1f);
        Gizmos.DrawLine(_headBone.position, _smoothedLookPosition);
    }
    #endregion
}
