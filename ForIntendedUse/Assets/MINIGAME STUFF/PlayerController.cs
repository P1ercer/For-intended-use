using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private float groundCheckDistance = 0.12f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Shooting")]
    [SerializeField] private Bullet bulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float bulletSpeed = 18f;

    private Rigidbody2D body;
    private Collider2D playerCollider;
    private float horizontalInput;
    private bool jumpRequested;
    private bool facingRight = true;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();

        body.bodyType = RigidbodyType2D.Dynamic;
        body.simulated = true;

        // Prevent Inspector constraints from locking horizontal movement.
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    private void Update()
    {
        ReadMovementInput();

        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpRequested = true;
        }

        HandleShooting();
    }

    private void FixedUpdate()
    {
        body.linearVelocity = new Vector2(
            horizontalInput * moveSpeed,
            body.linearVelocity.y);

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

    private void HandleShooting()
    {
        if (Mouse.current == null ||
            !Mouse.current.leftButton.wasPressedThisFrame ||
            bulletPrefab == null ||
            firePoint == null)
        {
            return;
        }

        Camera mainCamera = Camera.main;

        if (mainCamera == null)
        {
            return;
        }

        Vector2 mouseScreenPosition = Mouse.current.position.ReadValue();

        float cameraDepth = Mathf.Abs(
            mainCamera.transform.position.z - firePoint.position.z);

        Vector3 mouseWorldPosition = mainCamera.ScreenToWorldPoint(
            new Vector3(
                mouseScreenPosition.x,
                mouseScreenPosition.y,
                cameraDepth));

        Vector2 direction = (
            mouseWorldPosition - firePoint.position).normalized;

        if (direction.sqrMagnitude <= 0.001f)
        {
            return;
        }

        float angle = Mathf.Atan2(
            direction.y,
            direction.x) * Mathf.Rad2Deg;

        Quaternion bulletRotation = Quaternion.Euler(
            0f,
            0f,
            angle);

        Bullet bullet = Instantiate(
            bulletPrefab,
            firePoint.position,
            bulletRotation);

        bullet.Initialize(direction, bulletSpeed, gameObject);

        if (direction.x > 0f && !facingRight)
        {
            Flip();
        }
        else if (direction.x < 0f && facingRight)
        {
            Flip();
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

    private void Flip()
    {
        facingRight = !facingRight;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (facingRight ? 1f : -1f);
        transform.localScale = scale;
    }
}
