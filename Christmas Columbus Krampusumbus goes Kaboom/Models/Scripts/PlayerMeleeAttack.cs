using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Simple player attack script that damages KrampusumbusHealthAndBar in range.
/// Attach this to your Player GameObject (or assign attackOrigin).
/// </summary>
public class PlayerMeleeAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    public KeyCode attackKey = KeyCode.Mouse0;
    [Min(0.1f)] public float attackRange = 3.0f;
    [Min(0.05f)] public float attackCooldown = 0.5f;
    [Min(1f)] public float damage = 25f;
    public LayerMask hitLayers = ~0;
    public Transform attackOrigin;

    [Header("Events")]
    public UnityEvent onAttackPerformed;
    public UnityEvent<float> onEnemyHit;

    private float nextAttackTime;

    private void Awake()
    {
        if (attackOrigin == null)
            attackOrigin = transform;
    }

    private void Update()
    {
        if (Time.time < nextAttackTime)
            return;

        if (Input.GetKeyDown(attackKey))
        {
            PerformAttack();
        }
    }

    public void PerformAttack()
    {
        nextAttackTime = Time.time + attackCooldown;
        onAttackPerformed?.Invoke();

        Vector3 origin = attackOrigin != null ? attackOrigin.position : transform.position;
        Vector3 forward = attackOrigin != null ? attackOrigin.forward : transform.forward;

        Collider[] hits = Physics.OverlapSphere(origin + forward * (attackRange * 0.5f), attackRange * 0.65f, hitLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < hits.Length; i++)
        {
            KrampusumbusHealthAndBar health = hits[i].GetComponentInParent<KrampusumbusHealthAndBar>();
            if (health == null)
                health = hits[i].GetComponentInChildren<KrampusumbusHealthAndBar>();

            if (health != null && !health.IsDead)
            {
                health.TakeDamage(damage);
                onEnemyHit?.Invoke(damage);
                break;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = attackOrigin != null ? attackOrigin.position : transform.position;
        Vector3 forward = attackOrigin != null ? attackOrigin.forward : transform.forward;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(origin + forward * (attackRange * 0.5f), attackRange * 0.65f);
    }
}
