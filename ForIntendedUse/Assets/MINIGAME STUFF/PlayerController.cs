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
    private bool facingRight = true;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();

        body.bodyType = RigidbodyType2D.Dynamic;
        body.freezeRotation = true;
    }

    private void Update()
    {
        ReadMovementInput();
        HandleJump();
        HandleShooting();
    }

    private void FixedUpdate()
    {
        body.linearVelocity = new Vector2(
            horizontalInput * moveSpeed,
            body.linearVelocity.y);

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

        if (Keyboard.current.aKey.isPressed)
        {
            horizontalInput -= 1f;
        }

        if (Keyboard.current.dKey.isPressed)
        {
            horizontalInput += 1f;
        }
    }

    private void HandleJump()
    {
        if (Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame &&
            IsStandingOnGround())
        {
            body.linearVelocity = new Vector2(
                body.linearVelocity.x,
                jumpForce);
        }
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

        Vector3 mouseScreenPosition = Mouse.current.position.ReadValue();
        Vector3 mouseWorldPosition = mainCamera.ScreenToWorldPoint(
            mouseScreenPosition);

        Vector2 direction = (
            mouseWorldPosition - firePoint.position).normalized;

        if (direction == Vector2.zero)
        {
            return;
        }

        if (direction.x > 0f && !facingRight)
        {
            Flip();
        }
        else if (direction.x < 0f && facingRight)
        {
            Flip();
        }

        Bullet bullet = Instantiate(
            bulletPrefab,
            firePoint.position,
            Quaternion.identity);

        bullet.Initialize(direction, bulletSpeed, gameObject);
    }

    private bool IsStandingOnGround()
    {
        Bounds bounds = playerCollider.bounds;

        Vector2 rayOrigin = new Vector2(
            bounds.center.x,
            bounds.min.y - 0.01f);

        int layerMask = groundLayer.value;

        if (layerMask == 0)
        {
            layerMask = Physics2D.AllLayers;
        }

        RaycastHit2D hit = Physics2D.Raycast(
            rayOrigin,
            Vector2.down,
            groundCheckDistance,
            layerMask);

        return hit.collider != null &&
               hit.collider.CompareTag("ground");
    }

    private void Flip()
    {
        facingRight = !facingRight;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (facingRight ? 1f : -1f);
        transform.localScale = scale;
    }
}
