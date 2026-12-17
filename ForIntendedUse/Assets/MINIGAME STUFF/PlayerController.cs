using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private float groundCheckDistance = 0.12f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Slamming")]
    [SerializeField] private int maxSlams = 3;
    [SerializeField] private float slamRadius = 0.5f;
    [SerializeField] private float slamDistance = 1f;
    [SerializeField] private float slamDashSpeed = 8f;
    [SerializeField] private SlamCounter slamCounter;

    private Rigidbody2D body;
    private Collider2D playerCollider;
    private float horizontalInput;
    private bool jumpRequested;
    private bool facingRight = true;
    private int remainingSlams;
    private float pendingDashDirection;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();

        body.bodyType = RigidbodyType2D.Dynamic;
        body.simulated = true;

        // Prevent Inspector constraints from locking horizontal movement.
        body.constraints = RigidbodyConstraints2D.FreezeRotation;

        remainingSlams = Mathf.Max(0, maxSlams);
        if (slamCounter == null)
        {
            slamCounter = FindObjectOfType<SlamCounter>();
        }

        if (slamCounter == null)
        {
            slamCounter = CreateSlamCounter();
        }

        UpdateSlamCounter();
    }

    private void Update()
    {
        ReadMovementInput();

        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpRequested = true;
        }

        HandleSlam();
        HandleSlamDash();
    }

    private void FixedUpdate()
    {
        body.linearVelocity = new Vector2(
            horizontalInput * moveSpeed,
            body.linearVelocity.y);

        if (Mathf.Abs(pendingDashDirection) > 0.01f)
        {
            body.linearVelocity = new Vector2(
                pendingDashDirection * slamDashSpeed,
                body.linearVelocity.y);
            pendingDashDirection = 0f;
        }

        ApplyGroundSlopeMovement();

        if (jumpRequested && IsStandingOnGround())
        {
            body.linearVelocity = new Vector2(
                body.linearVelocity.x,
                jumpForce);

            jumpRequested = false;
        }

        if (horizontalInput > 0f && !facingRight)
        {
            Flip();
        }
        else if (horizontalInput < 0f && facingRight)
        {
            Flip();
        }
    }

    private SlamCounter CreateSlamCounter()
    {
        GameObject counterObject = new GameObject("SlamCounter");
        Canvas canvas = counterObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        counterObject.AddComponent<CanvasScaler>();
        counterObject.AddComponent<GraphicRaycaster>();

        SlamCounter counter = counterObject.AddComponent<SlamCounter>();
        RectTransform rectTransform =
            counter.GetComponent<RectTransform>();

        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = new Vector2(0f, 1f);
        rectTransform.pivot = new Vector2(0f, 1f);
        rectTransform.anchoredPosition = new Vector2(20f, -20f);
        rectTransform.sizeDelta = new Vector2(220f, 40f);

        return counter;
    }

    private void ReadMovementInput()
    {
        horizontalInput = 0f;

        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.aKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed)
        {
            horizontalInput -= 1f;
        }

        if (Keyboard.current.dKey.isPressed ||
            Keyboard.current.rightArrowKey.isPressed)
        {
            horizontalInput += 1f;
        }

        horizontalInput = Mathf.Clamp(horizontalInput, -1f, 1f);
    }

    private void HandleSlam()
    {
        if (Mouse.current == null ||
            !Mouse.current.leftButton.wasPressedThisFrame ||
            remainingSlams <= 0)
        {
            return;
        }

        RaycastHit2D hit = Physics2D.Raycast(
            playerCollider.bounds.center,
            Vector2.down,
            playerCollider.bounds.extents.y + slamDistance,
            groundLayer);

        if (hit.collider == null)
        {
            return;
        }

        GroundDiggable ground =
            hit.collider.GetComponentInParent<GroundDiggable>();

        if (ground == null)
        {
            return;
        }

        Vector2 craterPosition =
            hit.point + Vector2.down * slamRadius * 0.5f;
        ground.Dig(craterPosition, slamRadius);
        remainingSlams--;
        UpdateSlamCounter();
    }

    private void HandleSlamDash()
    {
        if (Mouse.current == null ||
            !Mouse.current.rightButton.wasPressedThisFrame ||
            remainingSlams <= 0)
        {
            return;
        }

        float direction = facingRight ? 1f : -1f;
        RaycastHit2D hit = Physics2D.Raycast(
            playerCollider.bounds.center,
            Vector2.right * direction,
            playerCollider.bounds.extents.x + slamDistance,
            groundLayer);

        if (hit.collider == null)
        {
            return;
        }

        GroundDiggable ground =
            hit.collider.GetComponentInParent<GroundDiggable>();

        if (ground == null)
        {
            return;
        }

        Vector2 craterPosition =
            hit.point + Vector2.right * direction * slamRadius * 0.5f;
        ground.Dig(craterPosition, slamRadius);
        remainingSlams--;
        pendingDashDirection = direction;
        UpdateSlamCounter();
    }

    private void UpdateSlamCounter()
    {
        if (slamCounter != null)
        {
            slamCounter.SetRemainingSlams(remainingSlams);
        }
    }

    private bool IsStandingOnGround()
    {
        Bounds bounds = playerCollider.bounds;

        Vector2 checkSize = new Vector2(
            bounds.size.x * 0.8f,
            groundCheckDistance);

        // Place the check below the player's collider.
        Vector2 checkPosition = new Vector2(
            bounds.center.x,
            bounds.min.y - groundCheckDistance * 0.5f);

        Collider2D[] surfaceColliders = Physics2D.OverlapBoxAll(
            checkPosition,
            checkSize,
            0f,
            Physics2D.AllLayers);

        foreach (Collider2D surfaceCollider in surfaceColliders)
        {
            if (surfaceCollider != null &&
                !surfaceCollider.transform.IsChildOf(transform))
            {
                return true;
            }
        }

        return false;
    }

    private void ApplyGroundSlopeMovement()
    {
        if (Mathf.Abs(horizontalInput) <= 0.01f ||
            !IsStandingOnGround())
        {
            return;
        }

        RaycastHit2D hit = Physics2D.Raycast(
            playerCollider.bounds.center,
            Vector2.down,
            playerCollider.bounds.extents.y + 0.3f,
            groundLayer);

        if (hit.collider == null)
        {
            return;
        }

        Vector2 tangent = new Vector2(
            hit.normal.y,
            -hit.normal.x).normalized;

        if (tangent.x * horizontalInput < 0f)
        {
            tangent = -tangent;
        }

        body.linearVelocity = tangent *
            (Mathf.Abs(horizontalInput) * moveSpeed);
    }

    private void Flip()
    {
        facingRight = !facingRight;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (facingRight ? 1f : -1f);
        transform.localScale = scale;
    }
}
