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
    private float energyAmount;

    // Variables important to the player moving.
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed;
    private Rigidbody2D rb;
    private float horizontalValue;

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
    private float originalJumpBufferTimer;
    public bool jumpBuffered = false;

    [Header("Fast Fall Properties")]
    [SerializeField] private float fastFallSpeed;
    public bool fastFallActive = false;
    private float originalGravityScale;
    private float yVelocity;

    [Header("Coyote Time Settings")]
    [SerializeField] private float coyoteTimer;
    private float originalCoyoteTimer;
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
    private bool isWallSliding;
    private bool isWallHanging;


    private IEnumerator jumpBufferLogic;
    private IEnumerator coyoteTimeLogic;
    #endregion

    #region Base Functions
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        originalGravityScale = rb.gravityScale;

        energyUsage = GetComponent<EnergyController>();
        energyAmount = energyUsage.energyAmount;
    }

    // Update is called once per frame
void Update()
{
    isGrounded = CheckGrounded();
    GroundedChecks();

    // Movement Logic
    if(!hasWallJumped)
    MovementLogic();

    // Wall Interaction Logic
    TouchingWall();
    WallJump();
    WallHang();
    WallSlide();

    // Jumping Logic
    JumpLogic();
    StartCoyoteTime();
    FastFall();
}
    #endregion

    #region Movement Logic
    public void Move(InputAction.CallbackContext context)
    {
        horizontalValue = context.ReadValue<Vector2>().x;
    }

    private void MovementLogic()
    {
        rb.linearVelocity = new Vector2(horizontalValue * moveSpeed, rb.linearVelocity.y);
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
        {
            if (isGrounded)
            {
                hasJumped = false;
            }
        }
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

    #region Wall Interaction Logic

    private void TouchingWall()
    {
        // Determine which direction the player is facing.
        if (horizontalValue != 0)
        {
            if (horizontalValue > 0)
            {
                wallDirection = 1;
            }
            else if (horizontalValue < 0)
            {
                wallDirection = -1;
            }
        }
        else
        {
            wallDirection = 100000;
        }

        // Calculate detection position from Transform center.
        Vector2 checkPos = (Vector2)transform.position + Vector2.right * wallDirection * wallCheckDistance;

        // Check for walls.
        isTouchingWall = Physics2D.OverlapCircle(checkPos, wallCheckerRadius, groundLayer) != null;
    }

    private void WallHang()
    {
        if (isTouchingWall && !isGrounded && rb.linearVelocity.y <= 0)
        {
            isWallHanging = true;
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        }
        else
        {
            isWallHanging = false;
        }
    }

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

            // Disable wall interactions.
            isWallHanging = false;
            isWallSliding = false;

            // Allow the player to jump again after leaving the wall.
            StartCoroutine(HasJumped());
            StartCoroutine(WallJumpTimer());

            Debug.Log("Wall Jump");
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;

        Vector2 checkPos = (Vector2)transform.position + Vector2.right * wallDirection * wallCheckDistance;

        Gizmos.DrawWireSphere(checkPos, wallCheckerRadius);
    }

    private void WallSlide()
    {
        if (isTouchingWall && !isGrounded && rb.linearVelocity.y < 0)
        {
            isWallSliding = true;

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, -wallSlideSpeed));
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
        float jumpBufferTimerOG = jumpBufferTimer;
        jumpBuffered = true;

        yield return new WaitForSeconds(jumpBufferTimer);

        jumpBuffered = false;
        jumpBufferTimer = jumpBufferTimerOG;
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
        //float coyoteTimerOG = coyoteTimer;
        coyoteTime = true;

        yield return new WaitForSeconds(coyoteTimer);

        coyoteTime = false;
        coyoteTimeAlreadyActived = true;
        //coyoteTimer = coyoteTimerOG;
    }
    #endregion

    #region Collision

    #endregion
}
