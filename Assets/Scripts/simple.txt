using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float speedMultiplier = 2f;
    public float jumpHeight = 2f; 
    private CharacterController characterController;

    [Header("Cameras & Rotation")]
    public GameObject firstPersonCamera;
    public GameObject thirdPersonCamera;

    public Camera firstPersonCameraComponent;
    public Camera thirdPersonCameraComponent;


    public float defaultFOV = 60f;
    public float sprintFOV = 75f;
    public float fovTransitionSpeed = 5f;
    public float mouseSensitivity = 15f;
    public float upDownLookLimit = 80f; // Stops the camera from flipping upside down
    
    [Header("Ground Check")]
    public Transform groundCheck;
    public float groundDistance = 0.4f;
    public LayerMask groundMask;

    [Header("Animation")]
    public Animator animator;

    private enum State {Idle, Walking, Running, Jumping};
    private State currentState = State.Idle;
    private bool isGrounded;
    private float verticalRotation = 0f; // Tracks up/down camera angle
    private Vector2 mouseInput;

    // Private variables for input
    private bool isMovingForward;
    private bool isMovingBackward;
    private bool isMovingLeft;
    private bool isMovingRight;
    private bool isSprinting;
    private bool jumpRequested;
    private bool isUsingFirstPersonCamera = true; // Defaulting to true based on your setup


    private Vector3 velocity = Vector3.zero;
    private float gravity = -9.81f; 

    void Start()
    {
        if(characterController==null){ characterController = GetComponent<CharacterController>();}
        if(animator == null){ animator = GetComponentInChildren<Animator>();}

        // Lock the mouse cursor to the center of the screen and hide it
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (firstPersonCamera != null){firstPersonCameraComponent = firstPersonCamera.GetComponent<Camera>();}
        if (thirdPersonCamera != null){thirdPersonCameraComponent = thirdPersonCamera.GetComponent<Camera>();}

        UpdateCameraViews();
    }

    void Update()
    {
        takeInput();
        updateState();
        handleAnimation();
        handleRotation();
        handleMovement();
        applyGravity(); 
        handleFOV();
    }

    private void takeInput()
    {
        // Read keyboard states directly without the 'anyKey' restriction
        isMovingForward = Keyboard.current.wKey.isPressed;
        isMovingBackward = Keyboard.current.sKey.isPressed;
        isMovingLeft = Keyboard.current.aKey.isPressed;
        isMovingRight = Keyboard.current.dKey.isPressed;
        
        // Sprint logic
        isSprinting = Keyboard.current.leftShiftKey.isPressed;

        // Jump Logic (Triggers once per tap)
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpRequested = true; 
        }

        // Camera Toggling (Triggers once per tap)
        if (Keyboard.current.vKey.wasPressedThisFrame)
        {
            isUsingFirstPersonCamera = !isUsingFirstPersonCamera;
            UpdateCameraViews();
        }
        
        // Mouse Input (Completely independent of the keyboard now!)
        if (Mouse.current != null)
        {
            mouseInput = Mouse.current.delta.ReadValue();
        }
    }

    private void updateState()
    {
        if (isGrounded)
        {
            if(isMovingForward || isMovingBackward || isMovingLeft || isMovingRight)
            {
                if(isSprinting){ currentState = State.Running;}
                else{ currentState = State.Walking;}
            }
            else
            {
                currentState = State.Idle;
            }
        }
        else
        {
            currentState = State.Jumping;
        }
    }

    private void handleAnimation()
    {
        if(animator == null){ return;}
        switch (currentState)
        {
            case State.Idle:
                animator.SetFloat("Speed", 0f,0.1f, Time.deltaTime);
                break;
            case State.Walking:
                animator.SetFloat("Speed",1f,0.1f, Time.deltaTime);
                break;
            case State.Running:
                animator.SetFloat("Speed",2f,0.1f, Time.deltaTime);
                break;
            case State.Jumping:
                animator.SetFloat("Speed", 3f,0.1f, Time.deltaTime);
                break;
        }
    }
    private void handleRotation()
    {
        // Calculate rotations based on mouse delta movement
        float mouseX = mouseInput.x * mouseSensitivity * Time.deltaTime;
        float mouseY = mouseInput.y * mouseSensitivity * Time.deltaTime;

        // --- HORIZONTAL ROTATION (Y-Axis) ---
        // Both 1PP and 3PP benefit from turning the player body left/right with the mouse
        transform.Rotate(Vector3.up * mouseX);

        // --- VERTICAL ROTATION (X-Axis) ---
        // Subtract because moving mouse UP means looking up (negative rotation on X-axis)
        verticalRotation -= mouseY;
        // Clamp the value so the player can't look past straight up or straight down
        verticalRotation = Mathf.Clamp(verticalRotation, -upDownLookLimit, upDownLookLimit);

        // Apply vertical rotation to whichever camera is currently active
        if (isUsingFirstPersonCamera)
        {
            firstPersonCamera.transform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
        }
        else
        {
            thirdPersonCamera.transform.localRotation = Quaternion.Euler(verticalRotation, 0f, 0f);
        }
    }

    private void handleMovement()
    {
        Vector3 moveDirection = Vector3.zero;
        if (isMovingForward){ moveDirection += transform.forward;}
        if (isMovingBackward){ moveDirection -= transform.forward; }
        if (isMovingLeft){ moveDirection -= transform.right; }
        if (isMovingRight){ moveDirection += transform.right; }

        moveDirection.Normalize();

        float finalSpeed = moveSpeed;
        if(isSprinting && moveDirection != Vector3.zero){ finalSpeed *= speedMultiplier;}
        characterController.Move(moveDirection * finalSpeed * Time.deltaTime);
    }

    private void applyGravity()
    {
        isGrounded = Physics.CheckSphere(groundCheck.position, groundDistance, groundMask);
        // 1. Check if the Character Controller is touching the floor
        if (isGrounded && velocity.y < 0)
        {
            // Set it to a small negative value instead of 0.
            // This forces the controller down firmly into the ground so 'isGrounded' stays reliable.
            velocity.y = -2f; 
        }
        if (jumpRequested)
        {
            if (isGrounded)
            {
                // Physics Formula: Velocity = Mathf.Sqrt(JumpHeight * -2 * Gravity)
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            
            // Clear the flag so we don't jump again next frame unless space is pressed again
            jumpRequested = false; 
        }

        // 2. Physics formula: velocity = gravity * time
        // We accumulate gravity over time to simulate acceleration (falling faster the longer you fall)
        velocity.y += 1.5f * gravity * Time.deltaTime;

        // 3. Move the character controller vertically based on the velocity vector
        // Multiplying by Time.deltaTime again here converts velocity to an actual distance displacement
        characterController.Move(velocity * Time.deltaTime);
    }

    private void handleFOV()
    {
        float targetFOV = defaultFOV;
        if(isSprinting && (isMovingForward || isMovingBackward || isMovingLeft || isMovingRight))
        {
            targetFOV = sprintFOV;
        }
        if(isUsingFirstPersonCamera && firstPersonCameraComponent != null)
        {
            firstPersonCameraComponent.fieldOfView = Mathf.Lerp(firstPersonCameraComponent.fieldOfView, targetFOV, fovTransitionSpeed * Time.deltaTime);
        }
        else if(!isUsingFirstPersonCamera && thirdPersonCameraComponent != null)
        {
            thirdPersonCameraComponent.fieldOfView = Mathf.Lerp(thirdPersonCameraComponent.fieldOfView, targetFOV, fovTransitionSpeed * Time.deltaTime);
        }
    }
    private void UpdateCameraViews()
    {
        firstPersonCamera.SetActive(isUsingFirstPersonCamera);
        thirdPersonCamera.SetActive(!isUsingFirstPersonCamera);
        
        // Reset local vertical rotation when swapping views so views don't snap weirdly
        verticalRotation = 0f;
        firstPersonCamera.transform.localRotation = Quaternion.identity;
        thirdPersonCamera.transform.localRotation = Quaternion.identity;
    }
}