using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    #region Constants
    private const int AIR_STATE_GROUNDED = 0;
    private const int AIR_STATE_JUMPING = 1;
    private const int AIR_STATE_FALLING = 2;
    
    private const float SPEED_STANDING = 1f;
    private const float SPEED_WALKING = 1f;
    private const float SPEED_SPRINTING = 2f;
    private const float SPEED_CROUCHING = 0.5f;
    private const float SPEED_DRIVING = 0f;
    #endregion

    #region Serialized Fields
    [SerializeField] private Animator _animator;
    [SerializeField] private float _distanceThresholdForJumpLandingAnimation = 2.0f;
    [SerializeField] private float _interpolationTime = 0.1f;
    #endregion

    #region Private Fields
    private int _airState;
    #endregion

    #region Public Methods
    /// <summary>
    /// Updates animator parameters based on player state, velocity, and input.
    /// Driven entirely by PlayerMasterScript's Update loop.
    /// Passes the true synchronized PlayerState directly into the visual engine.
    /// </summary>
    public void HandleAnimation(
        PlayerState state, 
        Vector3 velocity, 
        float distanceToGround, 
        Vector2 moveInput
        )
    {
        UpdateAirState(state, velocity, distanceToGround);
        UpdateSpeedParameter(state);
        UpdateDirectionalInput(moveInput);
    }
    #endregion

    #region Private Methods
    private void UpdateAirState(PlayerState state, Vector3 velocity, float distanceToGround)
    {
        if (state == PlayerState.Jumping)
        {
            _airState = AIR_STATE_JUMPING;
        }
        else if (state == PlayerState.Airborne)
        {
            _airState = DetermineAirborneState(velocity, distanceToGround);
        }
        else
        {
            _airState = AIR_STATE_GROUNDED;
        }

        _animator.SetInteger("AirState", _airState);
    }

    private int DetermineAirborneState(Vector3 velocity, float distanceToGround)
    {
        if (velocity.y < 0f)
        {
            return distanceToGround > _distanceThresholdForJumpLandingAnimation ? AIR_STATE_FALLING : AIR_STATE_GROUNDED;
        }
        return AIR_STATE_JUMPING;
    }

    private void UpdateSpeedParameter(PlayerState state)
    {
        float targetSpeedParameter = CalculateTargetSpeed(state);
        _animator.SetFloat("Speed", targetSpeedParameter, _interpolationTime, Time.deltaTime);
    }

    private float CalculateTargetSpeed(PlayerState state)
    {
        return state switch
        {
            PlayerState.Standing => SPEED_STANDING,
            PlayerState.Walking => SPEED_WALKING,
            PlayerState.Sprinting => SPEED_SPRINTING,
            PlayerState.Crouching => SPEED_CROUCHING,
            PlayerState.Driving => SPEED_DRIVING,
            _ => SPEED_STANDING
        };
    }

    private void UpdateDirectionalInput(Vector2 moveInput)
    {
        _animator.SetFloat("MoveX", moveInput.x, _interpolationTime, Time.deltaTime);
        _animator.SetFloat("MoveY", moveInput.y, _interpolationTime, Time.deltaTime);
    }
    #endregion
}