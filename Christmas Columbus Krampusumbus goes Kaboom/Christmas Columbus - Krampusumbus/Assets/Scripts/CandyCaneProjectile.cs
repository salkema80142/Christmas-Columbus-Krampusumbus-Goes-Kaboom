
using UnityEngine;

public class CandyCaneProjectile : MonoBehaviour
{
    public float damage = 25f;
    public float lifetime = 5f;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void OnCollisionEnter(Collision collision)
    {
        Destroy(gameObject);
    }
}
