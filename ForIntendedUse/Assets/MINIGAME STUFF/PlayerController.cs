using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float jumpForce = 12f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Shooting")]
    [SerializeField] private Bullet bulletPrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float bulletSpeed = 18f;

    private Rigidbody2D body;
    private bool facingRight = true;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        HandleJump();
        HandleShooting();
    }

    private void FixedUpdate()
    {
        float horizontalInput = Input.GetAxisRaw("Horizontal");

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

    private void HandleJump()
    {
        bool isGrounded = Physics2D.OverlapCircle(
            groundCheck.position,
            groundCheckRadius,
            groundLayer);

        if (isGrounded && Input.GetButtonDown("Jump"))
        {
            body.linearVelocity = new Vector2(
                body.linearVelocity.x,
                jumpForce);
        }
    }

    private void HandleShooting()
    {
        if (!Input.GetButtonDown("Fire1"))
        {
            return;
        }

        Bullet bullet = Instantiate(
            bulletPrefab,
            firePoint.position,
            Quaternion.identity);

        Vector2 direction = facingRight ? Vector2.right : Vector2.left;
        bullet.Initialize(direction, bulletSpeed, gameObject);
    }

    private void Flip()
    {
        facingRight = !facingRight;

        Vector3 scale = transform.localScale;
        scale.x = Mathf.Abs(scale.x) * (facingRight ? 1f : -1f);
        transform.localScale = scale;
    }

    private void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
