
using UnityEngine;
using TMPro;
using System.Collections;

public class PlayerHealth : MonoBehaviour
{
    [Header("Audio")]
    public AudioClip damageSound;
    [Range(0f, 1f)] public float damageVolume = 0.7f;
    private AudioSource damageAudio;

    void Awake() {
        LevelBalance.Apply(this);
        damageAudio = GetComponent<AudioSource>();
        if (damageAudio == null) damageAudio = gameObject.AddComponent<AudioSource>();
        damageAudio.playOnAwake = false;
        damageAudio.spatialBlend = 0f;
        if(SakuraAudio.Instance) damageAudio.outputAudioMixerGroup = SakuraAudio.Instance.sfxGroup;
    }
    void PlayDamageSound()
    {
        SakuraAudio.Play(SakuraAudio.Cue.Hit);
    }
    public int maxHealth;
    public float invulnerabilityTime;
    public float deathDelay;

    public TextMeshProUGUI healthText;

    private int currentHealth;
    private bool isInvulnerable = false;
    private bool isDead = false;

    private SpriteRenderer spriteRenderer;
    private Rigidbody2D rb;
    private PlayerMovement movement;
    private Animator animator;
    public HeartUI heartUI;
    void Start()
    {
        currentHealth = maxHealth;
        if (heartUI != null)
{
    heartUI.Initialize(maxHealth);
}

        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        movement = GetComponent<PlayerMovement>();
        animator = GetComponent<Animator>();

        UpdateHealthUI();
    }

    public void TakeDamage(int damage)
    {
        if (isInvulnerable || isDead || damage <= 0)
            return;

        PlayDamageSound();
        SakuraJuice.Play(SakuraJuice.Event.Hit, transform.position, spriteRenderer, true);
        currentHealth = Mathf.Max(
            0, currentHealth - damage
            
        );

        UpdateHealthUI();

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            if (animator != null)
                animator.SetTrigger("Damage");

            StartCoroutine(Invulnerability());
        }
    }

    public void InstantKill()
{
    if (isDead) return;

    PlayDamageSound();
    currentHealth = 0;
    UpdateHealthUI();
    Die();
}
    public void Heal(int amount)
    {
        if (isDead) return;

        currentHealth = Mathf.Min(
            maxHealth,
            currentHealth + amount
        );

        UpdateHealthUI();

    }

    void UpdateHealthUI()
{

    if (heartUI != null)
    {
        heartUI.UpdateHearts(currentHealth);
    }
    else
    {
        Debug.LogError("HeartUI is not assigned!");
    }
}

IEnumerator Invulnerability()
{
    isInvulnerable = true;

    yield return new WaitForSeconds(.1f); // Let the hit flash remain visible before blinking.
    float timer = .1f;

    while (timer < invulnerabilityTime)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled =
                !spriteRenderer.enabled;
        }

        yield return new WaitForSeconds(0.15f);
        timer += 0.15f;
    }

    if (spriteRenderer != null)
    {
        spriteRenderer.enabled = true;
    }

    isInvulnerable = false;
}

    void Die()
    {
        if (isDead) return;

        isDead = true;
        SakuraAudio.Play(SakuraAudio.Cue.Death);
        SakuraJuice.Play(SakuraJuice.Event.Death, transform.position);
        StopAllCoroutines();

        if (spriteRenderer != null)
    spriteRenderer.enabled = true;

if (movement != null)
    movement.enabled = false;

if (rb != null)
    rb.linearVelocity = Vector2.zero;

        if (animator != null)
        {
            animator.ResetTrigger("Damage");
            animator.SetTrigger("Death");
        }

        StartCoroutine(DeathSequence());
    }

    IEnumerator DeathSequence()
    {
        yield return new WaitForSeconds(deathDelay);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }
}
