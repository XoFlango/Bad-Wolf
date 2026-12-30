using System.Collections.Generic;
using UnityEngine;

public class ProjectileBehavior : MonoBehaviour
{
    [Header("Configurações")]
    public float speed = 20f;
    public int damage = 10;
    public float lifeTime = 5f;

    [Header("Perfuração (Sniper)")]
    public bool pierceEnemies = false;
    public int maxPierceCount = 0;

    [Header("Explosivo (Foguete)")]
    public bool explodeOnImpact = false;
    public float explosionRadius = 3f;
    public GameObject explosionPrefab;
    public GameObject smokeTrailPrefab;
    public float smokeTrailInterval = 0.055f;

    [Header("Efeitos")]
    public GameObject impactEffect;

    private Rigidbody2D rb;
    private readonly HashSet<Collider2D> hitColliders = new HashSet<Collider2D>();
    private int piercedCount = 0;
    private float nextSmokeTime = 0f;
    private bool hasDetonated = false;

    public void Configure(int weaponDamage, float areaRadius, GameObject customExplosionPrefab, GameObject customSmokePrefab)
    {
        if (weaponDamage > 0) damage = weaponDamage;
        if (areaRadius > 0f) explosionRadius = areaRadius;
        if (customExplosionPrefab != null) explosionPrefab = customExplosionPrefab;
        if (customSmokePrefab != null) smokeTrailPrefab = customSmokePrefab;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (rb != null)
            rb.linearVelocity = transform.right * speed;

        nextSmokeTime = Time.time + 0.02f;
        Destroy(gameObject, lifeTime);
    }

    void Update()
    {
        if (smokeTrailPrefab != null && Time.time >= nextSmokeTime)
        {
            nextSmokeTime = Time.time + smokeTrailInterval;
            Instantiate(smokeTrailPrefab, transform.position - transform.right * 0.25f, Quaternion.identity);
        }
    }

    void OnTriggerEnter2D(Collider2D hitInfo)
    {
        if (hasDetonated || hitInfo == null) return;

        bool isWall = IsWallCollider(hitInfo);
        bool isEnemy = hitInfo.CompareTag("Enemy");
        bool isBoss = hitInfo.CompareTag("Boss");
        bool isProp = hitInfo.CompareTag("Prop");

        if (!isEnemy && !isBoss && !isProp && !isWall) return;

        if (explodeOnImpact)
        {
            Detonate();
            Destroy(gameObject);
            return;
        }

        if (pierceEnemies)
        {
            if (isWall)
            {
                SpawnImpactEffect();
                Destroy(gameObject);
                return;
            }

            if (hitColliders.Contains(hitInfo)) return;
            hitColliders.Add(hitInfo);

            ApplyDamageToCollider(hitInfo, damage);
            piercedCount++;
            if (maxPierceCount > 0 && piercedCount >= maxPierceCount)
            {
                Destroy(gameObject);
            }
            return;
        }

        ApplyDamageToCollider(hitInfo, damage);
        SpawnImpactEffect();
        Destroy(gameObject);
    }

    private void SpawnImpactEffect()
    {
        if (impactEffect != null)
            Instantiate(impactEffect, transform.position, Quaternion.identity);
    }

    public void Detonate()
    {
        if (hasDetonated) return;
        hasDetonated = true;
        DetonateArea(transform.position, explosionRadius, damage, explosionPrefab != null ? explosionPrefab : impactEffect);
    }

    public static bool IsWallCollider(Collider2D col)
    {
        if (col == null) return false;
        int obstaclesLayer = LayerMask.NameToLayer("Obstacles");
        return col.CompareTag("Wall") || (obstaclesLayer >= 0 && col.gameObject.layer == obstaclesLayer);
    }

    public static bool IsLowObstacle(Collider2D col)
    {
        if (col == null) return false;
        int propsLayer = LayerMask.NameToLayer("Props");
        int tilemapLayer = LayerMask.NameToLayer("TileMap");
        return col.CompareTag("Prop")
            || (propsLayer >= 0 && col.gameObject.layer == propsLayer)
            || (tilemapLayer >= 0 && col.gameObject.layer == tilemapLayer);
    }

    public static bool ApplyDamageToCollider(Collider2D hitInfo, int dmg)
    {
        if (hitInfo == null) return false;

        if (hitInfo.CompareTag("Enemy") || hitInfo.CompareTag("Boss"))
        {
            EnemyHealth enemyHealth = hitInfo.GetComponent<EnemyHealth>() ?? hitInfo.GetComponentInParent<EnemyHealth>();
            if (enemyHealth != null)
            {
                enemyHealth.TakeDamage(dmg);
                return true;
            }
        }
        else if (hitInfo.CompareTag("Prop"))
        {
            Health propHealth = hitInfo.GetComponent<Health>() ?? hitInfo.GetComponentInParent<Health>();
            if (propHealth != null && !propHealth.isPlayer)
            {
                propHealth.TakeDamage(dmg);
                return true;
            }
        }
        return false;
    }

    public static void DetonateArea(Vector3 center, float radius, int dmg, GameObject expPrefab)
    {
        if (expPrefab != null)
            Instantiate(expPrefab, center, Quaternion.identity);

        Collider2D[] hits = Physics2D.OverlapCircleAll(center, radius);
        HashSet<GameObject> damagedRoots = new HashSet<GameObject>();

        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit.CompareTag("Player")) continue;

            EnemyHealth eh = hit.GetComponent<EnemyHealth>() ?? hit.GetComponentInParent<EnemyHealth>();
            if (eh != null && damagedRoots.Add(eh.gameObject))
            {
                eh.TakeDamage(dmg);
                continue;
            }

            Health hp = hit.GetComponent<Health>() ?? hit.GetComponentInParent<Health>();
            if (hp != null && !hp.isPlayer && damagedRoots.Add(hp.gameObject))
            {
                hp.TakeDamage(dmg);
            }
        }
    }
}
