using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;


public class BasePlayerMovement : MonoBehaviour
{
    #region Variables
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
    [SerializeField] private BoxCollider2D groundedChecker;
    public bool isGrounded = true;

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

    private IEnumerator jumpBufferLogic;
    private IEnumerator coyoteTimeLogic;
    #endregion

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
        MovementLogic();

        JumpLogic();
        FastFall();
    }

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
    public void Jump(InputAction.CallbackContext context)
    {
        // Run jump logic when jump button is pressed.
        if (context.performed)
        {
            jumpBufferLogic = JumpBuffer();
            StartCoroutine(jumpBufferLogic);

            Debug.Log("Jump Input Pressed!");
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

                StartCoroutine(HasJumped());
            }
        }
    }

    private void FastFall()
    {
        if (fastFallActive)
        {
            if (isGrounded == false)
            {
                rb.gravityScale = fastFallSpeed;
            }
        }
    }
    #endregion

    #region Jump IEnums
    IEnumerator HasJumped()
    {
        justJumped = true;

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

    IEnumerator CoyoteTimer()
    {
        float coyoteTimerOG = coyoteTimer;
        coyoteTime = true;

        yield return new WaitForSeconds(coyoteTimer);

        coyoteTime = false;
        coyoteTimer = coyoteTimerOG;
    }
    #endregion

    #region Collision
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Ground"))
        {
            rb.gravityScale = originalGravityScale;

            isGrounded = true;
            fastFallActive = false;
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Ground"))
        {
            isGrounded = false;

            if (!justJumped)
            {
                coyoteTimeLogic = CoyoteTimer();
                StartCoroutine(coyoteTimeLogic);
            }
        }
    }
    #endregion
}
