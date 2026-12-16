using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Bullet : MonoBehaviour
{
    [SerializeField] private float lifetime = 3f;

    private Rigidbody2D body;
    private bool hasHit;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    public void Initialize(Vector2 direction, float speed, GameObject owner)
    {
        body.linearVelocity = direction.normalized * speed;

        Collider2D bulletCollider = GetComponent<Collider2D>();
        Collider2D[] ownerColliders = owner.GetComponentsInChildren<Collider2D>();

        foreach (Collider2D ownerCollider in ownerColliders)
        {
            Physics2D.IgnoreCollision(bulletCollider, ownerCollider);
        }

        Destroy(gameObject, lifetime);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (hasHit)
        {
            return;
        }

        GroundDiggable ground =
            collision.collider.GetComponentInParent<GroundDiggable>();

        if (ground != null && collision.contactCount > 0)
        {
            ground.Dig(collision.GetContact(0).point);
        }

        hasHit = true;
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit)
        {
            return;
        }

        GroundDiggable ground =
            other.GetComponentInParent<GroundDiggable>();

        if (ground != null)
        {
            ground.Dig(transform.position);
        }

        hasHit = true;
        Destroy(gameObject);
    }
}