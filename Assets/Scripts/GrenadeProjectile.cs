using UnityEngine;

public class GrenadeProjectile : MonoBehaviour
{
    [Header("Combate")]
    public float speed = 10f;
    public int damage = 45;
    public float fuseTime = 2.0f;
    public float explosionRadius = 2.5f;

    [Header("Efeitos")]
    public GameObject explosionPrefab;
    public GameObject bounceSmokePrefab;

    [Header("Arco & Quique (Obstáculos Baixos)")]
    public float initialHeight = 0.25f;
    public float initialZVelocity = 4.4f;
    public float gravity = 15.0f;
    public float bounceDamping = 0.62f;
    public float horizontalBounceDamping = 0.82f;
    public float lowObstacleClearanceHeight = 0.14f;

    [Header("Referências Visuais")]
    public Transform visualTransform;
    public Transform shadowTransform;

    private Rigidbody2D rb;
    private Vector2 moveDir = Vector2.right;
    private float currentSpeed;
    private float zHeight;
    private float zVel;
    private float lastPeakZVel;
    private float elapsed;
    private float spinSign = 1f;
    private bool hasDetonated = false;

    public void Configure(int weaponDamage, float areaRadius, GameObject customExplosionPrefab, GameObject customSmokePrefab)
    {
        if (weaponDamage > 0) damage = weaponDamage;
        if (areaRadius > 0f) explosionRadius = areaRadius;
        if (customExplosionPrefab != null) explosionPrefab = customExplosionPrefab;
        if (customSmokePrefab != null) bounceSmokePrefab = customSmokePrefab;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        moveDir = ((Vector2)transform.right).normalized;
        spinSign = moveDir.x >= 0f ? 1f : -1f;

        // Mantém a raiz sem rotação para o arco vertical (+Y) e sombra funcionarem em qualquer direção
        transform.rotation = Quaternion.identity;

        currentSpeed = speed;
        if (rb != null) rb.linearVelocity = moveDir * currentSpeed;

        zHeight = initialHeight;
        zVel = initialZVelocity;
        lastPeakZVel = initialZVelocity;
        UpdateVisualTransform();
    }

    void Update()
    {
        if (hasDetonated) return;

        elapsed += Time.deltaTime;
        if (elapsed >= fuseTime)
        {
            Explode();
            return;
        }

        zVel -= gravity * Time.deltaTime;
        zHeight += zVel * Time.deltaTime;

        if (zHeight <= 0f)
        {
            zHeight = 0f;
            zVel = Mathf.Max(1.6f, lastPeakZVel * bounceDamping);
            lastPeakZVel = zVel;
            currentSpeed *= horizontalBounceDamping;
            if (rb != null) rb.linearVelocity = moveDir * currentSpeed;

            if (bounceSmokePrefab != null)
                Instantiate(bounceSmokePrefab, transform.position, Quaternion.identity);
        }

        UpdateVisualTransform();
    }

    private void UpdateVisualTransform()
    {
        if (visualTransform != null)
        {
            visualTransform.localPosition = new Vector3(0f, zHeight, 0f);
            visualTransform.Rotate(0f, 0f, -spinSign * 420f * Time.deltaTime);
        }
        if (shadowTransform != null)
        {
            float shadowScale = Mathf.Lerp(0.95f, 0.45f, Mathf.Clamp01(zHeight / 1.1f));
            shadowTransform.localScale = new Vector3(shadowScale, shadowScale * 0.55f, 1f);
        }
    }

    void OnTriggerEnter2D(Collider2D hitInfo)
    {
        if (hasDetonated || hitInfo == null) return;

        // Impacto direto em inimigo, boss ou parede alta explode imediatamente
        if (hitInfo.CompareTag("Enemy") || hitInfo.CompareTag("Boss") || ProjectileBehavior.IsWallCollider(hitInfo))
        {
            Explode();
            return;
        }

        // Quica por cima de obstáculos baixos (Prop / Props / TileMap) sem detonar prematuramente
        if (ProjectileBehavior.IsLowObstacle(hitInfo))
        {
            if (zHeight < lowObstacleClearanceHeight)
            {
                zHeight = lowObstacleClearanceHeight;
                zVel = Mathf.Max(zVel, 3.0f);
                lastPeakZVel = Mathf.Max(lastPeakZVel, zVel);
                if (bounceSmokePrefab != null)
                    Instantiate(bounceSmokePrefab, transform.position, Quaternion.identity);
            }
        }
    }

    public void Explode()
    {
        if (hasDetonated) return;
        hasDetonated = true;
        ProjectileBehavior.DetonateArea(transform.position, explosionRadius, damage, explosionPrefab);
        Destroy(gameObject);
    }
}
