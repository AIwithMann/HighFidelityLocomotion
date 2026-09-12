using UnityEngine;

public class PlayerBodyIK : MonoBehaviour
{
    #region Serialized Fields
    [SerializeField] private Animator _animator;
    [SerializeField] private CharacterController _characterController;
    [SerializeField] private float _bodyPositionOffsetY = 0.96f;

    //Jump Spring
    [SerializeField] private float _springStiffness = 400f;
    [SerializeField] private float _springDamping = 28f;
    [SerializeField] private float _launchDipFactor = 0.15f; // tune by feel
    #endregion

    #region Private Fields
    private PlayerState _playerState;
    
    //Jump Spring
    private float _hipOffsetY = 0f;
    private float _hipOffsetVelocity = 0f;
    #endregion

    #region Unity Lifecycle
    private void Start()
    {
        if (_animator == null) _animator = GetComponent<Animator>();
        if (_characterController == null) _characterController = GetComponent<CharacterController>();
    }
    #endregion

    #region Public Methods
    public void SetState(PlayerState playerState)
    {
        _playerState = playerState;
    }

    public void ApplyLaunchImpulse(float launchVelocity)
    {
        _hipOffsetVelocity -= launchVelocity * _launchDipFactor;
    }
    #endregion

    #region Unity Callbacks
    private void OnAnimatorIK(int layerIndex)
    {
        if (_animator == null || _characterController == null) return;

        // Override body position to match character controller position
        // This can be expanded with spring-damper system for smoother transitions
        if(_playerState == PlayerState.Launch || _playerState == PlayerState.Fall || _playerState == PlayerState.Impact)
        {
            // Spring-damper system for hip offset during jumps
            float force = -_springStiffness * _hipOffsetY - _springDamping * _hipOffsetVelocity;
            _hipOffsetVelocity += force * Time.deltaTime;
            _hipOffsetY += _hipOffsetVelocity * Time.deltaTime;

            Vector3 targetPos = _characterController.transform.position + Vector3.up * _bodyPositionOffsetY;
            targetPos.y += _hipOffsetY; // additive on top of your already-solved physics position

            _animator.bodyPosition = targetPos;
        }
    }
    #endregion
}
