
using UnityEngine;

public class PresentExplosion : MonoBehaviour
{
    [Header("Explosion Settings")]
    public float explosionRadius = 5f;
    public float explosionForce = 700f;
    public float lifetime = 5f;

    private bool hasExploded;

    void Start()
    {
        Destroy(gameObject, lifetime);
    }

    void OnCollisionEnter(Collision collision)
    {
        Explode();
    }

    void Explode()
    {
        if (hasExploded)
            return;

        hasExploded = true;

        CreateExplosionEffect();

        Collider[] hitObjects =
            Physics.OverlapSphere(transform.position, explosionRadius);

        foreach (Collider hit in hitObjects)
        {
            Rigidbody rb = hit.GetComponentInParent<Rigidbody>();

            if (rb != null)
            {
                rb.AddExplosionForce(
                    explosionForce,
                    transform.position,
                    explosionRadius
                );
            }
        }

        Destroy(gameObject);
    }

    void CreateExplosionEffect()
    {
        GameObject effect = new GameObject("ChristmasPresentExplosion");
        effect.transform.position = transform.position;

        // RED EXPLOSION
        CreateBurst(effect.transform, "Red Blast",
            new Color(1f, 0.03f, 0.08f),
            65, 9f, 0.35f, 1.1f, 0.4f);

        // GREEN EXPLOSION
        CreateBurst(effect.transform, "Green Blast",
            new Color(0.05f, 1f, 0.2f),
            65, 11f, 0.25f, 1.3f, 0.5f);

        // WHITE SPARKS
        CreateBurst(effect.transform, "White Sparks",
            Color.white,
            45, 13f, 0.12f, 0.7f, 0.3f);

        // CENTRAL FLASH
        CreateFlash(effect.transform);

        // SMOKE
        CreateSmoke(effect.transform);

        Destroy(effect, 4f);
    }

    void CreateBurst(
        Transform parent,
        string effectName,
        Color color,
        int amount,
        float speed,
        float size,
        float particleLifetime,
        float radius)
    {
        GameObject obj = new GameObject(effectName);
        obj.transform.SetParent(parent);
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = particleLifetime;
        main.startSpeed = speed;
        main.startSize = size;
        main.startColor = color;
        main.maxParticles = amount + 10;
        main.gravityModifier = 0.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)amount)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.7f, 0.7f),
                new Keyframe(1f, 0f)
            )
        );

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(color, 0f),
                new GradientColorKey(color, 0.7f),
                new GradientColorKey(Color.white, 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 0.6f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        colorOverLifetime.color = gradient;

        SetParticleMaterial(ps);
        ps.Play();
    }

    void CreateFlash(Transform parent)
    {
        GameObject obj = new GameObject("White Explosion Flash");
        obj.transform.SetParent(parent);
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 0.15f;
        main.loop = false;
        main.startLifetime = 0.2f;
        main.startSpeed = 0f;
        main.startSize = 2.5f;
        main.startColor = Color.white;
        main.maxParticles = 2;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, 1)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 0.3f),
                new Keyframe(0.3f, 1.5f),
                new Keyframe(1f, 0f)
            )
        );

        SetParticleMaterial(ps);
        ps.Play();
    }

    void CreateSmoke(Transform parent)
    {
        GameObject obj = new GameObject("Christmas Explosion Smoke");
        obj.transform.SetParent(parent);
        obj.transform.localPosition = Vector3.zero;

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = 1.5f;
        main.startSpeed = 2f;
        main.startSize = 0.8f;
        main.startColor = new Color(0.8f, 1f, 0.85f, 0.5f);
        main.maxParticles = 30;
        main.gravityModifier = -0.15f;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, 20)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.4f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(
            1f,
            new AnimationCurve(
                new Keyframe(0f, 0.5f),
                new Keyframe(1f, 2f)
            )
        );

        var color = ps.colorOverLifetime;
        color.enabled = true;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(Color.white, 0f),
                new GradientColorKey(new Color(0.5f, 1f, 0.6f), 1f)
            },
            new GradientAlphaKey[]
            {
                new GradientAlphaKey(0.5f, 0f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        color.color = gradient;

        SetParticleMaterial(ps);
        ps.Play();
    }

    void SetParticleMaterial(ParticleSystem ps)
    {
        ParticleSystemRenderer particleRenderer =
            ps.GetComponent<ParticleSystemRenderer>();

        Shader shader =
            Shader.Find("Universal Render Pipeline/Particles/Unlit");

        if (shader == null)
            shader = Shader.Find("Particles/Standard Unlit");

        if (shader != null)
        {
            particleRenderer.material = new Material(shader);
        }
    }
}
