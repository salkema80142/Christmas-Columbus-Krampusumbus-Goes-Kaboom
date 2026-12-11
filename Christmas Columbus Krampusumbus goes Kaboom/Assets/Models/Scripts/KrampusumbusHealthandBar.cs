using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Manages enemy health, updates a UI Slider or filled Image health bar,
/// and triggers KrampusumbusEnemyAI.Die() when health reaches 0.
/// </summary>
public class KrampusumbusHealthAndBar : MonoBehaviour
{
    [Header("Health")]
    [Min(1f)] public float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    [Header("Health Bar UI (Optional)")]
    public Slider healthSlider;
    public Image healthFillImage;
    public bool hideBarWhenDead = true;
    public GameObject healthBarRoot;

    [Header("References")]
    public KrampusumbusEnemyAI enemyAI;
    public bool playHitReactionOnDamage = true;

    [Header("Events")]
    public UnityEvent<float, float> onHealthChanged;
    public UnityEvent onDamaged;
    public UnityEvent onDied;

    public float CurrentHealth => currentHealth;
    public bool IsDead => currentHealth <= 0f;

    private void Awake()
    {
        if (enemyAI == null)
            enemyAI = GetComponentInParent<KrampusumbusEnemyAI>();
        if (enemyAI == null)
            enemyAI = GetComponent<KrampusumbusEnemyAI>();

        currentHealth = maxHealth;
        RefreshUI();
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        onDamaged?.Invoke();
        onHealthChanged?.Invoke(currentHealth, maxHealth);
        RefreshUI();

        if (currentHealth <= 0f)
        {
            HandleDeath();
        }
        else if (playHitReactionOnDamage && enemyAI != null)
        {
            enemyAI.PlayHitReaction();
        }
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f)
            return;

        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        onHealthChanged?.Invoke(currentHealth, maxHealth);
        RefreshUI();
    }

    private void HandleDeath()
    {
        if (enemyAI != null)
            enemyAI.Die();

        if (hideBarWhenDead && healthBarRoot != null)
            healthBarRoot.SetActive(false);

        onDied?.Invoke();
    }

    private void RefreshUI()
    {
        float ratio = maxHealth > 0f ? currentHealth / maxHealth : 0f;

        if (healthSlider != null)
        {
            healthSlider.minValue = 0f;
            healthSlider.maxValue = maxHealth;
            healthSlider.value = currentHealth;
        }

        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = ratio;
        }
    }
}
