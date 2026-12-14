using UnityEngine;

public class PlayerFootIK : MonoBehaviour
{
    #region Serialized Fields

    [Header("References")]
    [SerializeField] private Animator _animator;
    [SerializeField] private LayerMask _groundMask;
    [SerializeField] private CharacterController _characterController;

    [Header("Sphere Cast")]
    [SerializeField] private float _sphereCastRadius = 0.1f;
    [SerializeField] private float _sphereCastMaxDistance = 1f;

    [Header("Higher Level Settings")]
    [SerializeField] private bool _swapFeet = false;
    [SerializeField] private float _maxIKWeight = 1f;
    [SerializeField] private float _maxIKRotationWeight = 1f;

    [Header("Step/Slope Settings")]
    [SerializeField] private float _maxStepHeight = 0.5f;
    [SerializeField] private float _pelvisAdjustmentSpeed = 5f;

    [Header("Jump Settings")]
    [SerializeField] private float _jumpStateWeight = 0.2f;

    #endregion

    #region Public Fields

    public float _lastPelvisOffset;

    #endregion

    #region Private Fields

    private PlayerState _playerState;

    private Vector3 _leftFootPosition;
    private Vector3 _rightFootPosition;

    private Vector3 _leftFootLocalPosition;
    private Vector3 _rightFootLocalPosition;

    private Quaternion _leftFootRotation;
    private Quaternion _rightFootRotation;

    private Quaternion _originalBodyRotation;
    private Quaternion _correctedBodyRotation;
    private Quaternion _bodyRotationDelta;

    private RaycastHit _leftGroundHit;
    private RaycastHit _rightGroundHit;

    private bool _leftGroundDetected;
    private bool _rightGroundDetected;

    private float _leftTerrainDelta;
    private float _rightTerrainDelta;

    private float _capsuleBase;
    private float _pelvisOffset;

    #endregion

    #region Public Methods

    public void SetGroundMask(LayerMask groundMask) => _groundMask = groundMask;

    public void SetState(PlayerState state) => _playerState = state;

    #endregion

    #region Unity Lifecycle

    private void Start()
    {
        if (_animator == null)
            _animator = GetComponent<Animator>();

        if (_characterController == null)
            _characterController = GetComponent<CharacterController>();

        if (_groundMask == 0)
            _groundMask = LayerMask.GetMask("Default", "Ground", "Environment");

        if (_animator == null || !_animator.isHuman)
        {
            Debug.LogError("PlayerFootIK needs a Humanoid Animator.");
            enabled = false;
            return;
        }
    }

    private void OnAnimatorIK(int layerIndex)
    {
        CaptureAnimatedFeet();
        CorrectBodyRotation();
        ReconstructFootTransforms();
        CacheCapsuleBase();
        SphereCast();
        SetIKWeights();
        SolveIKPositions();
        SolveIKRotation();
        SolvePelvisPosition();
    }

    #endregion

    #region Animation Capture

    private void CaptureAnimatedFeet()
    {
        Vector3 bodyPosition = _animator.bodyPosition;
        _originalBodyRotation = _animator.bodyRotation;

        Vector3 leftFootWorld = _animator.GetIKPosition(AvatarIKGoal.LeftFoot);
        Vector3 rightFootWorld = _animator.GetIKPosition(AvatarIKGoal.RightFoot);

        _leftFootRotation = _animator.GetIKRotation(AvatarIKGoal.LeftFoot);
        _rightFootRotation = _animator.GetIKRotation(AvatarIKGoal.RightFoot);

        _leftFootLocalPosition = Quaternion.Inverse(_originalBodyRotation) * (leftFootWorld - bodyPosition);
        _rightFootLocalPosition = Quaternion.Inverse(_originalBodyRotation) * (rightFootWorld - bodyPosition);
    }

    #endregion

    #region Body Rotation

    private void CorrectBodyRotation()
    {
        _correctedBodyRotation = Quaternion.AngleAxis(180f, Vector3.up) * _originalBodyRotation;
        _bodyRotationDelta = _correctedBodyRotation * Quaternion.Inverse(_originalBodyRotation);

        _animator.bodyRotation = _correctedBodyRotation;
    }

    #endregion

    #region Foot Reconstruction

    private void ReconstructFootTransforms()
    {
        Vector3 bodyPosition = _animator.bodyPosition;

        Vector3 leftFootWorld = bodyPosition + _correctedBodyRotation * _leftFootLocalPosition;
        Vector3 rightFootWorld = bodyPosition + _correctedBodyRotation * _rightFootLocalPosition;

        Quaternion leftFootWorldRotation = _bodyRotationDelta * _leftFootRotation;
        Quaternion rightFootWorldRotation = _bodyRotationDelta * _rightFootRotation;

        if (_swapFeet)
        {
            _leftFootPosition = rightFootWorld;
            _rightFootPosition = leftFootWorld;
            _leftFootRotation = rightFootWorldRotation;
            _rightFootRotation = leftFootWorldRotation;
        }
        else
        {
            _leftFootPosition = leftFootWorld;
            _rightFootPosition = rightFootWorld;
            _leftFootRotation = leftFootWorldRotation;
            _rightFootRotation = rightFootWorldRotation;
        }
    }

    #endregion

    #region Ground Detection

    private void CacheCapsuleBase()
    {
        _capsuleBase = transform.position.y + _characterController.center.y - (_characterController.height * 0.5f);
    }

    private void SphereCast()
    {
        _leftGroundDetected = Physics.SphereCast(_leftFootPosition, _sphereCastRadius, Vector3.down, out _leftGroundHit, _sphereCastMaxDistance, _groundMask);
        _rightGroundDetected = Physics.SphereCast(_rightFootPosition, _sphereCastRadius, Vector3.down, out _rightGroundHit, _sphereCastMaxDistance, _groundMask);
    }

    #endregion

    #region IK

    private void SetIKWeights()
    {
        if(_playerState == PlayerState.Launch || _playerState == PlayerState.Fall || _playerState == PlayerState.Impact)
        {
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, _jumpStateWeight);
            _animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, _jumpStateWeight);
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, _jumpStateWeight);
            _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, _jumpStateWeight);
            return;
        }

        _animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, _maxIKWeight);
        _animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, _maxIKWeight);


        if(_animator.GetFloat("Speed") < 0.8f)
        {
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, _maxIKRotationWeight);
            _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, _maxIKRotationWeight);
        }
        else
        {
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0f);
            _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0f);
        }
    }

    private void SolveIKPositions()
    {
        _leftTerrainDelta = _leftGroundDetected ? _leftGroundHit.point.y - _capsuleBase : 0f;
        _rightTerrainDelta = _rightGroundDetected ? _rightGroundHit.point.y - _capsuleBase : 0f;

        SolveFootPosition(AvatarIKGoal.LeftFoot, _leftFootPosition, _leftGroundDetected, _leftGroundHit);
        SolveFootPosition(AvatarIKGoal.RightFoot, _rightFootPosition, _rightGroundDetected, _rightGroundHit);
    }

    private float SolveFootPosition(AvatarIKGoal footGoal, Vector3 animatedFootPosition, bool groundDetected, RaycastHit groundHit)
    {
        if (!groundDetected)
        {
            _animator.SetIKPosition(footGoal, animatedFootPosition);
            return 0f;
        }

        float terrainDelta = groundHit.point.y - _capsuleBase;
        Vector3 targetPosition = animatedFootPosition + Vector3.up * terrainDelta;

        _animator.SetIKPosition(footGoal, targetPosition);

        return terrainDelta;
    }

    private void SolveIKRotation()
    {
        SolveFootRotation(AvatarIKGoal.LeftFoot, _leftFootRotation, _leftGroundDetected, _leftGroundHit);
        SolveFootRotation(AvatarIKGoal.RightFoot, _rightFootRotation, _rightGroundDetected, _rightGroundHit);
    }

    private void SolveFootRotation(AvatarIKGoal footGoal, Quaternion animatedFootRotation, bool groundDetected, RaycastHit groundHit)
    {
        if (!groundDetected)
        {
            _animator.SetIKRotation(footGoal, animatedFootRotation);
            return;
        }

        Vector3 footUp = animatedFootRotation * Vector3.up;
        Quaternion alignment = Quaternion.FromToRotation(footUp, groundHit.normal);
        Quaternion targetRotation = alignment * animatedFootRotation;

        _animator.SetIKRotation(footGoal, targetRotation);
    }

    private void SolvePelvisPosition()
    {
        float dl = _leftGroundDetected ? _leftTerrainDelta : 0f;
        float dr = _rightGroundDetected ? _rightTerrainDelta : 0f;

        float pelvisChange;

        if (_leftGroundDetected && _rightGroundDetected)
            pelvisChange = Mathf.Min(dl, dr);
        else if (_leftGroundDetected)
            pelvisChange = dl;
        else if (_rightGroundDetected)
            pelvisChange = dr;
        else
            pelvisChange = 0f;

        pelvisChange = Mathf.Clamp(pelvisChange, -_maxStepHeight, _maxStepHeight);

        _pelvisOffset = Mathf.Lerp(_pelvisOffset, pelvisChange, _pelvisAdjustmentSpeed * Time.deltaTime);

        // Don't apply pelvis offset during jump states - let animation drive vertical motion
        if(_playerState != PlayerState.Launch && _playerState != PlayerState.Fall && _playerState != PlayerState.Impact)
        {
            _animator.bodyPosition += Vector3.up * _pelvisOffset;
        }
    }

    #endregion
}