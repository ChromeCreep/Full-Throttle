using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

public class BasePlayerMovement : MonoBehaviour
{
    #region Variables
    // Used from other scripts.
    private EnergyController energyUsage;
    public Timer timer;
    private bool startedLevel;
    private float energyAmount;

    AudioManager audioManager;

    // Variables important to the player moving.
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed;
    [SerializeField] private float maxMoveSpeed;
    [HideInInspector] public Rigidbody2D rb;
    private float horizontalValue;
    public float verticalValue;

    [Header("Acceleration Settings")]
    public float moveAcceleration; //The speed at which our player accelerates to max speed, can be set to runMaxSpeed for instant acceleration down to 0 for none at all
    [HideInInspector] public float moveAccelAmount; //The actual force (multiplied with speedDiff) applied to the player.
    public float moveDecceleration; //The speed at which our player decelerates from their current speed, can be set to runMaxSpeed for instant deceleration down to 0 for none at all
    [HideInInspector] public float moveDeccelAmount; //Actual force (multiplied with speedDiff) applied to the player .
    [Space(5)]
    [Range(0f, 1)] public float accelInAir; //Multipliers applied to acceleration rate when airborne.
    [Range(0f, 1)] public float deccelInAir;
    [Space(5)]

    // Variables important to the player jumping.
    [Header("Jump Settings")]
    [SerializeField] private float jumpHeight;
    [SerializeField] private Transform groundedChecker;
    [SerializeField] private float groundedCheckRadius;
    [SerializeField] private LayerMask groundLayer;
    public bool hasJumped;
    public bool isGrounded;

    // Variables to allow jump buffering.
    [Header("Jump Buffer Settings")]
    [SerializeField] private float jumpBufferTimer;
    public bool jumpBuffered = false;

    [Header("Fast Fall Properties")]
    [SerializeField] private float fastFallSpeed;
    public bool fastFallActive = false;
    private float originalGravityScale;

    [Header("Coyote Time Settings")]
    [SerializeField] private float coyoteTimer;
    public bool coyoteTime = false;
    public bool justJumped;

    [Header("Wall Interaction Settings")]
    [SerializeField] private float wallCheckerRadius;
    private int wallDirection;
    [SerializeField] private float wallSlideSpeed;
    [SerializeField] private float wallCheckDistance;
    [SerializeField] private Vector2 wallJumpForce;
    [SerializeField] private float wallJumpTimer;
    private bool hasWallJumped;
    private bool isTouchingWall;
    public bool isWallSliding;
    private bool isWallHanging;

    [Header("Dash Settings")]
    public float dashLength;
    public float dashDistance;
    public bool canDash = true;
    public bool isDashing = false;
    public TrailRenderer trailRenderer;

    [Header("Visual Settings")]
    public ParticleSystem dustTrail;

    bool movingDown;

    private IEnumerator jumpBufferLogic;
    private IEnumerator coyoteTimeLogic;
    #endregion

    #region Base Functions
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        audioManager = GameObject.FindGameObjectWithTag("Audio").GetComponent<AudioManager>();

        originalGravityScale = rb.gravityScale;

        energyUsage = GetComponent<EnergyController>();

        startedLevel = false;
    }

    // Update is called once per frame
    void Update()
    {
        energyAmount = energyUsage.energyAmount;

        isGrounded = CheckGrounded();
        GroundedChecks();

        FacingDirection();

        // Movement Logic

        if (horizontalValue != 0)
        {
            isMoving = true;
        }
        else
        {
            isMoving = false;
        }

        if (horizontalValue != 0 && !startedLevel)
        {
            timer.StartTimer();
            startedLevel = true;
        }

        // Wall Interaction Logic
        TouchingWall();
        WallJump();
        //WallHang();
        WallSlide();
            

        // Jumping Logic
        JumpLogic();
        StartCoyoteTime();
        FastFall();

        //Visuals
        DustEffectHandler();
    }

    private void FixedUpdate()
    {
        if ((!hasWallJumped))
            MovementLogic();
    }
    #endregion

    #region Movement Logic

    public bool isMoving;

    public void Move(InputAction.CallbackContext context)
    {
        horizontalValue = context.ReadValue<Vector2>().x;
        verticalValue = context.ReadValue<Vector2>().y;
    }

    private void MovementLogic()
    {
        float lerpAmount = 1;
        float accelRate;

        // Calculate the direction we want to move in and our desired velocity.
        float targetSpeed = horizontalValue * maxMoveSpeed;
        // We can reduce are control using Lerp() this smooths changes to are direction and speed.
        targetSpeed = Mathf.Lerp(rb.linearVelocityX, targetSpeed, lerpAmount);

        // To understand the syntax, understand this: The ? operator is an if statment, whereas the : operator is an else statement.
        // So what this is saying is if the targetspeed is above the bare minimum, then accelerate, else, deccelerate.
        // It's shorthand basically.
        if (isGrounded)
            accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? moveAccelAmount : moveDeccelAmount;
        else
            accelRate = (Mathf.Abs(targetSpeed) > 0.01f) ? moveAccelAmount * accelInAir : moveDeccelAmount * deccelInAir;

        float speedDif = targetSpeed - rb.linearVelocityX;
        
        // Calculate force along x-axis to apply to the player.
        float movement = speedDif * accelRate;

        //Convert this to a vector and apply to rigidbody
        if(!isDashing)
        rb.AddForce(movement * Vector2.right, ForceMode2D.Force);
    }

    float directionValue;

    private void FacingDirection()
    {
        if (horizontalValue > 0)
            directionValue = 1;
        else if(horizontalValue < 0)
            directionValue = -1;
    }
    #endregion

    #region Jump Logic
    private bool CheckGrounded()
    {
        return Physics2D.OverlapCircle(groundedChecker.position, groundedCheckRadius, groundLayer);
    }

    void GroundedChecks()
    {
        // If the player has jumped and is landing.
        if (hasJumped && !justJumped)
            if (isGrounded)        
                hasJumped = false;
    }

    public void Jump(InputAction.CallbackContext context)
    {
        // Run jump logic when jump button is pressed.
        if (context.performed)
        {
            jumpBufferLogic = JumpBuffer();
            StartCoroutine(jumpBufferLogic);

        }
        // Trigger fast fall if they let go of the jump button.
        else if (context.canceled && !isGrounded)
        {
            fastFallActive = true;
        }
    }

    private void JumpLogic()
    {
        if ((coyoteTime && jumpBuffered) || (isGrounded && jumpBuffered))
        {
            if (!justJumped)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpHeight);
                coyoteTime = false;
                audioManager.PlaySFX(audioManager.jump);

                StartCoroutine(HasJumped());
                Debug.Log("Ground Jump");
            }
        }
    }

    void StartCoyoteTime()
    {
        if(!coyoteTimeAlreadyActived && !hasJumped)
        {
            if(!coyoteTime && !isGrounded)
            {
                coyoteTimeLogic = CoyoteTimer();
                StartCoroutine(coyoteTimeLogic);
            }
        }
        else
        {
            coyoteTime = false;
        }

        if (isGrounded)
        {
            coyoteTimeAlreadyActived = false;
        }
    }

    private void FastFall()
    {
        // If the player is fast falling, make them fall faster. (Holy coding.)
        if (fastFallActive)
        {
            if (!isGrounded)
            {
                rb.gravityScale = fastFallSpeed;
            }
            else if (isGrounded)
            {
                fastFallActive = false;
                rb.gravityScale = originalGravityScale;
            }
        }
    }
    #endregion

    #region Dash Logic

    public void StartDash(InputAction.CallbackContext context)
    {
        if (context.started)
        { 
            if (energyUsage.energyAmount > 0)
            {
                StartCoroutine(TimedDash(dashLength));
                energyUsage.energyAmount -= 1;
                audioManager.PlaySFX(audioManager.dash);
            }
        }
    }

    private IEnumerator TimedDash(float dashTime)
    {
        isDashing = true;
        canDash = false;
        if (isWallSliding || isWallHanging)
        {
            rb.constraints = RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation;
            rb.linearVelocity = new Vector2(0, rb.linearVelocityY);
            rb.linearVelocity = new Vector2(dashDistance * (directionValue * -1), rb.linearVelocityY);
            trailRenderer.emitting = true;
        }
        else
        {
            rb.constraints = RigidbodyConstraints2D.FreezePositionY | RigidbodyConstraints2D.FreezeRotation;
            rb.linearVelocity = new Vector2(0, rb.linearVelocityY);
            rb.linearVelocity = new Vector2(dashDistance * directionValue, rb.linearVelocityY);
            trailRenderer.emitting = true;
        }

            yield return new WaitForSeconds(dashTime);

        rb.linearVelocity = new Vector2(rb.linearVelocity.x / 2, rb.linearVelocityY);
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        isDashing = false;
        canDash = true;

        yield return new WaitForSeconds(0.2f);
        trailRenderer.emitting = false;
    }

    #endregion

    #region Wall Interaction Logic

    private void TouchingWall()
    {
        // Determine which direction the player is facing.
        if (horizontalValue != 0)
        {
            if (horizontalValue > 0)
                wallDirection = 1;
            else if (horizontalValue < 0)
                wallDirection = -1;
        }
        else if (horizontalValue == 0)
        {
            if(rb.linearVelocityX > 0)
                wallDirection = 1;
            
            if(rb.linearVelocityX < 0)
                wallDirection = -1;
        }
        else if (horizontalValue == 0 && rb.linearVelocityX == 0)
        {
            wallDirection = 0;
        }

        // Calculate detection position from Transform center.
        Vector2 checkPos = (Vector2)transform.position + Vector2.right * wallDirection * wallCheckDistance;

        // Check for walls.
        isTouchingWall = Physics2D.OverlapCircle(checkPos, wallCheckerRadius, groundLayer) != null;
    }

    //private void WallHang()
    //{
    //    if (isTouchingWall && !isGrounded && rb.linearVelocity.y <= 0)
    //    {
    //        isWallHanging = true;
    //        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
    //    }
    //    else
    //        isWallHanging = false;
    //}

    private void WallJump()
    {
        if (isTouchingWall && !isGrounded && !justJumped && jumpBuffered)
        {
            // Launch the player away from the wall.
            rb.linearVelocity = new Vector2(-wallDirection * wallJumpForce.x, wallJumpForce.y);

            // Reset jump states.
            jumpBuffered = false;
            coyoteTime = false;
            hasJumped = true;
            justJumped = true;
            fastFallActive = false;
            rb.gravityScale = originalGravityScale;

            // Disable wall interactions.
            isWallHanging = false;
            isWallSliding = false;

            // Allow the player to jump again after leaving the wall.
            StartCoroutine(HasJumped());
            StartCoroutine(WallJumpTimer());

            audioManager.PlaySFX(audioManager.jump);
            Debug.Log("Wall Jump");
        }
    }

    private void WallSlide()
    {
        if (isTouchingWall && !isGrounded && rb.linearVelocity.y < 0 && verticalValue >= 0)
        {
            isWallSliding = true;

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -wallSlideSpeed));
        }
        else if (isTouchingWall && !isGrounded && verticalValue < 0)
        {
            isWallSliding = true;

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -wallSlideSpeed * 6));
        }
        else
        {
            isWallSliding = false;
        }
    }


    #endregion

    #region Jump IEnums
    IEnumerator HasJumped()
    {
        justJumped = true;
        hasJumped = true;

        yield return new WaitForSeconds(jumpBufferTimer);

        justJumped = false;
    }

    IEnumerator JumpBuffer()
    {
        jumpBuffered = true;

        yield return new WaitForSeconds(jumpBufferTimer);

        jumpBuffered = false;
    }

    IEnumerator WallJumpTimer()
    {
        hasWallJumped = true;

        yield return new WaitForSeconds(wallJumpTimer);

        hasWallJumped = false;
    }

    bool coyoteTimeAlreadyActived;

    IEnumerator CoyoteTimer()
    {
        coyoteTime = true;

        yield return new WaitForSeconds(coyoteTimer);

        coyoteTime = false;
        coyoteTimeAlreadyActived = true;
    }
    #endregion

    #region Collision

    #endregion



    void DustEffectHandler()
    {
        if(isMoving && isGrounded)
        {
            dustTrail.Play();
        }
    }

    private void OnDrawGizmos()
    {
        // Wall Detection Radius
        Gizmos.color = Color.red;
        Vector2 checkPos = (Vector2)transform.position + Vector2.right * wallDirection * wallCheckDistance;
        Gizmos.DrawWireSphere(checkPos, wallCheckerRadius);
    }

    // Unity Callback, called when the inspector updates.
    private void OnValidate()
    {
        // Calculate our run acceleration & deceleration forces using formula: amount = ((1 / Time.fixedDeltaTime) * acceleration) / runMaxSpeed.
        moveAccelAmount = (50 * moveAcceleration) / maxMoveSpeed;
        moveDeccelAmount = (50 * moveDecceleration) / maxMoveSpeed;
    }
}
