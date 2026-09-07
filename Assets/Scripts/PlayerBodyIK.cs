using UnityEngine;

public class PlayerBodyIK : MonoBehaviour
{
    #region Serialized Fields
    [SerializeField] private Animator _animator;
    [SerializeField] private CharacterController _characterController;
    [SerializeField] private float _bodyPositionOffsetY = 0.96f;
    #endregion

    #region Unity Lifecycle
    private void Start()
    {
        if (_animator == null) _animator = GetComponent<Animator>();
        if (_characterController == null) _characterController = GetComponent<CharacterController>();
    }
    #endregion

    #region Unity Callbacks
    private void OnAnimatorIK(int layerIndex)
    {
        if (_animator == null || _characterController == null) return;

        // Override body position to match character controller position
        // This can be expanded with spring-damper system for smoother transitions
        _animator.bodyPosition = _characterController.transform.position + Vector3.up * _bodyPositionOffsetY;
    }
    #endregion
}
