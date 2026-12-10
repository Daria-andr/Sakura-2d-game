using UnityEngine;
using System.Collections;

// Pooled bullet (Assignment 14-15, part B): taken from SakuraPool on shot,
// returned to the pool on hit or after its lifetime — never Destroy()ed in normal play.
public class Bullet : MonoBehaviour
{
    [Header("Bullet Settings")]
    public float speed;
    public float lifetime;
    public int damage;

    [Header("Hit Animation")]
    public float hitAnimationDuration;

    private int direction = 1;
    private bool hasHit = false;

    private Animator animator;
    private Rigidbody2D rb;
    private Collider2D bulletCollider;
    private SpriteRenderer sr;
    private WaitForSeconds hitWait;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

    void Awake() {
        LevelBalance.Apply(this);
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        bulletCollider = GetComponent<Collider2D>();
        sr = GetComponent<SpriteRenderer>();
        hitWait = new WaitForSeconds(hitAnimationDuration);
    }

    void OnEnable()
    {
        // Reset everything a previous use may have changed.
        hasHit = false;
        if (bulletCollider != null) bulletCollider.enabled = true;
        if (rb != null) { rb.simulated = true; rb.linearVelocity = Vector2.zero; }
        if (animator != null) { animator.Rebind(); animator.Update(0f); }
        StartCoroutine(Expire());
    }

    IEnumerator Expire()
    {
        yield return new WaitForSeconds(lifetime);
        if (!hasHit) SakuraPool.Release(gameObject);
    }

    public void SetDirection(int newDirection)
    {
        direction = newDirection >= 0 ? 1 : -1;
        if (sr != null)
            sr.flipX = direction < 0;
    }

    void FixedUpdate()
    {
        if (hasHit) return;
        // Non-allocating cast: CircleCastAll created a new array every physics step.
        int count = Physics2D.CircleCast(transform.position, 0.06f, Vector2.right * direction,
            new ContactFilter2D().NoFilter(), hits, Mathf.Max(0, speed) * Time.fixedDeltaTime);
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.collider == bulletCollider || hit.collider.transform.IsChildOf(transform)) continue;
            OnTriggerEnter2D(hit.collider);
            if (hasHit) return;
        }
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(direction * speed, 0f);
        }
        else
        {
            transform.position += Vector3.right * direction * speed * Time.fixedDeltaTime;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (hasHit) return;

        if (other.GetComponentInParent<PlayerMovement>() != null)
            return;

        BossController boss = other.GetComponentInParent<BossController>();
        if (boss != null)
        {
            boss.TakeDamage(damage);
            StartCoroutine(PlayHitAnimation());
            return;
        }

        Enemy enemy = other.GetComponentInParent<Enemy>();
        if (enemy != null)
        {
            enemy.TakeDamage(damage);
            StartCoroutine(PlayHitAnimation());
            return;
        }

        if (other.CompareTag("Ground"))
        {
            StartCoroutine(PlayHitAnimation());
        }
    }

    IEnumerator PlayHitAnimation()
    {
        hasHit = true;

        if (bulletCollider != null)
            bulletCollider.enabled = false;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
        }

        if (animator != null)
        {
            animator.SetTrigger("Hit");
        }

        yield return hitWait;

        SakuraPool.Release(gameObject);
    }
}
