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
    [SerializeField] private float _maxPitch = 45f;
    [SerializeField] private float _minPitch = -45f;

    [Header("Body Influence")]
    [Range(0f, 1f)] [SerializeField] private float _bodyWeight = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float _headWeight = 1f;
    [Range(0f, 1f)] [SerializeField] private float _eyesWeight = 1f;
    #endregion

    #region Private Fields
    private Transform _headBone;
    private Vector3 _smoothedLookPosition;
    private float _currentIKWeight;
    private PlayerState _playerState;
    private Transform _headAnchor;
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
    #endregion

    #region Unity Lifecycle
    private void Start()
    {
        if (_animator == null)
        {
            _animator = GetComponent<Animator>();
        }

        // Cache head bone transform
        if (_animator != null)
        {
            _headBone = _animator.GetBoneTransform(HumanBodyBones.Head);
        }

        // Initialize look position
        _smoothedLookPosition = Vector3.zero;
    }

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

        // Calculate look target based on head anchor rotation
        Vector3 lookTarget = CalculateLookTarget();

        // Smooth the look position
        _smoothedLookPosition = Vector3.Lerp(_smoothedLookPosition, lookTarget, Time.deltaTime * _smoothingSpeed);

        // Apply IK
        _animator.SetLookAtWeight(_currentIKWeight, _bodyWeight, _headWeight, _eyesWeight);
        _animator.SetLookAtPosition(_smoothedLookPosition);
    }
    #endregion

    #region Private Methods
    private void UpdateIKWeights()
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
        return _playerState == PlayerState.Airborne || 
               _playerState == PlayerState.Jumping ||
               _playerState == PlayerState.Sprinting;
    }

    private void ResetHeadIK()
    {
        _animator.SetLookAtWeight(0f);
    }

    private Vector3 CalculateLookTarget()
    {
        // Get the head anchor from camera controller
        Transform headAnchor = _headAnchor;
        if (headAnchor == null || _headBone == null) return _headBone.position + _headBone.forward * _lookDistance;

        // Calculate look direction from head anchor's forward vector
        Vector3 lookDirection = headAnchor.forward;

        // Apply pitch clamping in local space
        Vector3 localLookDir = _headBone.InverseTransformDirection(lookDirection);
        float pitch = Mathf.Asin(localLookDir.y) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(pitch, _minPitch, _maxPitch);

        // Recalculate direction with clamped pitch
        Quaternion clampedRotation = Quaternion.Euler(pitch, 0f, 0f);
        Vector3 clampedLookDir = _headBone.TransformDirection(clampedRotation * Vector3.forward);

        // Calculate target position
        return _headBone.position + clampedLookDir * _lookDistance;
    }

    // Public method for external access if needed
    public Vector3 GetSmoothedLookPosition() => _smoothedLookPosition;

    private void OnDrawGizmos()
    {
        if (Application.isPlaying && _headBone != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(_smoothedLookPosition, 0.1f);
            Gizmos.DrawLine(_headBone.position, _smoothedLookPosition);
        }
    }
    #endregion
}
