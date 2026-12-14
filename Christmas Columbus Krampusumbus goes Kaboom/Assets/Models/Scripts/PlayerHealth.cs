using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Tracks player health, updates an optional UI Slider or Image bar,
/// and fires events when hurt or defeated.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [Min(1f)] public float maxHealth = 100f;
    [SerializeField] private float currentHealth;
    [Min(0f)] public float invulnerabilityDuration = 0.35f;

    [Header("Optional UI")]
    public Slider healthSlider;
    public Image healthFillImage;

    [Header("Events")]
    public UnityEvent<float, float> onHealthChanged;
    public UnityEvent onPlayerDamaged;
    public UnityEvent onPlayerDied;

    private float invulnerableUntil;

    public float CurrentHealth => currentHealth;
    public bool IsDead => currentHealth <= 0f;

    private void Awake()
    {
        currentHealth = maxHealth;
        RefreshUI();
    }

    public void TakeDamage(float amount)
    {
        if (IsDead || amount <= 0f || Time.time < invulnerableUntil)
            return;

        currentHealth = Mathf.Max(0f, currentHealth - amount);
        invulnerableUntil = Time.time + invulnerabilityDuration;

        onPlayerDamaged?.Invoke();
        onHealthChanged?.Invoke(currentHealth, maxHealth);
        RefreshUI();

        if (currentHealth <= 0f)
        {
            onPlayerDied?.Invoke();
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
