using UnityEngine;
using System.Collections;
using Unity.Cinemachine;

public enum WeaponType
{
    Pistol = 0,
    AssaultRifle = 1,
    Shotgun = 2,
    SMG = 3,
    SniperRifle = 4,
    Crossbow = 5,
    RocketLauncher = 6,
    Minigun = 7,
    GrenadeLauncher = 8
}

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class WeaponController : MonoBehaviour
{
    [Header("Interface")]
    public Sprite iconUI;

    [Header("Configuração Geral")]
    public WeaponType weaponType;
    public GameObject projectilePrefab;
    public Transform firePoint;

    [Header("Combate")]
    public float fireRate = 0.5f;
    public int damage = 10;

    [Header("Precisão (Spread)")]
    [Tooltip("Graus de variação do tiro. 0 = laser perfeito. 5 = espalhamento leve.")]
    public float bulletSpread = 3f;

    [Header("Áudio")]
    public AudioClip shootSound;
    public AudioClip reloadSound;

    [Header("Munição e Recarga")]
    public int maxAmmo = 30;
    public int currentAmmo;
    public float reloadDuration = 2.0f;

    private bool isReloading = false;
    private PlayerAmmoInventory playerAmmoInv;

    [Header("Shotgun")]
    public int pellets = 3;
    public float spreadAngle = 15f;
    public float kickbackForce = 5f;

    [Header("Explosivos (Foguete / Granada)")]
    public float explosionRadius = 2.8f;
    public GameObject explosionPrefab;
    public GameObject smokeTrailPrefab;

    [Header("Arremesso (Throw)")]
    public float throwForce = 15f;
    public float throwSpin = 720f;
    public int throwDamage = 5;

    // Estados Internos
    private float nextFireTime = 0f;
    private float pickupAllowedTime = 0f;
    private bool isEquipped = false;
    private Rigidbody2D rb;
    private Collider2D col;
    private CinemachineImpulseSource impulseSource;

    private bool IsAutomatic =>
        weaponType == WeaponType.AssaultRifle ||
        weaponType == WeaponType.SMG ||
        weaponType == WeaponType.Minigun;

    void Awake()
    {
        EnsureComponents();
        currentAmmo = maxAmmo;
    }

    void Start()
    {
        RefreshAmmoInventory();
    }

    private void EnsureComponents()
    {
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (col == null) col = GetComponent<Collider2D>();
        if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
    }

    private void RefreshAmmoInventory()
    {
        if (playerAmmoInv == null && transform.parent != null)
            playerAmmoInv = transform.parent.GetComponentInParent<PlayerAmmoInventory>();
    }

    void Update()
    {
        isEquipped = transform.parent != null;
        if (!isEquipped) return;

        HandleShooting();
        HandleReload();
    }

    private AudioSource GetPlayerAudio()
    {
        if (transform.parent == null) return null;

        AudioSource playerAudio = transform.parent.GetComponentInParent<AudioSource>();
        if (playerAudio == null)
        {
            playerAudio = transform.parent.gameObject.AddComponent<AudioSource>();
            playerAudio.playOnAwake = false;
        }

        return playerAudio;
    }

    void HandleShooting()
    {
        if (isReloading) return;

        bool triggerPulled = IsAutomatic ? Input.GetButton("Fire1") : Input.GetButtonDown("Fire1");

        if (triggerPulled && Time.time >= nextFireTime)
        {
            if (currentAmmo > 0)
            {
                Shoot();
                nextFireTime = Time.time + fireRate;
            }
            else if (!TryReload() && Input.GetButtonDown("Fire1"))
            {
                Debug.Log("Clic! Sem munição. R para recarregar.");
            }
        }
    }

    void Shoot()
    {
        currentAmmo--;
        RefreshAmmoInventory();

        int reserve = (playerAmmoInv != null) ? playerAmmoInv.GetAmmoCount(weaponType) : 0;
        Debug.Log($"[ARMA] {weaponType} | Pente: {currentAmmo}/{maxAmmo} | Bolso: {reserve}");

        if (shootSound != null)
        {
            AudioSource pAudio = GetPlayerAudio();
            if (pAudio != null) pAudio.PlayOneShot(shootSound);
        }

        switch (weaponType)
        {
            case WeaponType.Pistol:
            case WeaponType.AssaultRifle:
            case WeaponType.SMG:
            case WeaponType.Crossbow:
                FireSingleWithSpread();
                break;

            case WeaponType.SniperRifle:
                FireSingleWithSpread();
                ApplyRecoil(kickbackForce, true);
                break;

            case WeaponType.Minigun:
                FireSingleWithSpread();
                ApplyRecoil(kickbackForce, false);
                break;

            case WeaponType.RocketLauncher:
            case WeaponType.GrenadeLauncher:
                FireSingleWithSpread();
                ApplyRecoil(kickbackForce, true);
                break;

            case WeaponType.Shotgun:
                FireShotgun();
                break;
        }
    }

    private void FireSingleWithSpread()
    {
        float randomSpread = Random.Range(-bulletSpread, bulletSpread);
        SpawnProjectile(Quaternion.Euler(0, 0, randomSpread));
    }

    void SpawnProjectile(Quaternion rotationOffset)
    {
        if (projectilePrefab == null || firePoint == null) return;

        GameObject projGo = Instantiate(projectilePrefab, firePoint.position, firePoint.rotation * rotationOffset);
        if (projGo.TryGetComponent(out ProjectileBehavior pb))
        {
            pb.Configure(damage, explosionRadius, explosionPrefab, smokeTrailPrefab);
        }
        else if (projGo.TryGetComponent(out GrenadeProjectile gp))
        {
            gp.Configure(damage, explosionRadius, explosionPrefab, smokeTrailPrefab);
        }
    }

    void FireShotgun()
    {
        int count = Mathf.Max(1, pellets);
        for (int i = 0; i < count; i++)
        {
            float currentAngle = count == 1
                ? 0f
                : -spreadAngle / 2f + (spreadAngle / (count - 1)) * i;
            SpawnProjectile(Quaternion.Euler(0, 0, currentAngle));
        }

        ApplyRecoil(kickbackForce, true);
    }

    private void ApplyRecoil(float force, bool cameraShake)
    {
        if (cameraShake && impulseSource != null)
            impulseSource.GenerateImpulse();

        if (force <= 0f || firePoint == null || transform.parent == null) return;

        Vector2 recoilDir = -firePoint.right;
        if (transform.parent.TryGetComponent(out Rigidbody2D pRb))
        {
            pRb.AddForce(recoilDir * force, ForceMode2D.Impulse);
        }

        PlayerController player = transform.parent.GetComponentInParent<PlayerController>();
        if (player != null)
        {
            player.ApplyKnockback(recoilDir, force);
        }
    }

    void HandleReload()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            TryReload();
        }
    }

    public bool TryReload()
    {
        if (isReloading || transform.parent == null) return false;
        RefreshAmmoInventory();

        if (playerAmmoInv == null || currentAmmo >= maxAmmo) return false;
        if (playerAmmoInv.GetAmmoCount(weaponType) <= 0)
        {
            Debug.Log($"Sem munição reserva de {weaponType} no inventário!");
            return false;
        }

        StartCoroutine(ReloadRoutine());
        return true;
    }

    IEnumerator ReloadRoutine()
    {
        if (transform.parent == null) yield break;
        RefreshAmmoInventory();

        if (playerAmmoInv == null || currentAmmo >= maxAmmo) yield break;

        int needed = maxAmmo - currentAmmo;
        if (playerAmmoInv.GetAmmoCount(weaponType) <= 0) yield break;

        isReloading = true;

        if (reloadSound != null)
        {
            AudioSource pAudio = GetPlayerAudio();
            if (pAudio != null) pAudio.PlayOneShot(reloadSound);
        }

        yield return new WaitForSeconds(reloadDuration);

        int received = playerAmmoInv.TakeAmmo(weaponType, needed);
        if (received > 0) currentAmmo += received;

        isReloading = false;
    }

    public void PerformThrow(Vector2 direction)
    {
        Disconnect(false);
        rb.linearVelocity = direction * throwForce;
        rb.angularVelocity = -throwSpin;
    }

    public void PerformDrop(Vector3 dropPosition)
    {
        Disconnect(true);
        transform.position = dropPosition;
        rb.linearVelocity = new Vector2(Random.Range(-0.5f, 0.5f), 0);
    }

    void Disconnect(bool keepTriggerPickup)
    {
        EnsureComponents();
        StopAllCoroutines();
        isReloading = false;
        pickupAllowedTime = Time.time + 0.65f;

        transform.parent = null;
        isEquipped = false;
        gameObject.SetActive(true);
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0;
            rb.linearDamping = 4f;
        }
        if (col != null)
            col.isTrigger = keepTriggerPickup;
    }

    void OnDisable()
    {
        isReloading = false;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (rb.linearVelocity.magnitude > 2f && collision.gameObject.CompareTag("Enemy"))
        {
            if (collision.gameObject.TryGetComponent(out Health enemy))
            {
                enemy.TakeDamage(throwDamage);
            }
        }
        rb.linearVelocity *= 0.3f;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!isEquipped && Time.time >= pickupAllowedTime && other.CompareTag("Player"))
        {
            EnsureComponents();
            if (other.TryGetComponent(out WeaponInventory inventory))
            {
                if (rb != null)
                {
                    rb.bodyType = RigidbodyType2D.Kinematic;
                    rb.linearVelocity = Vector2.zero;
                    rb.angularVelocity = 0;
                    rb.linearDamping = 0f;
                }
                if (col != null) col.isTrigger = true;

                inventory.CollectWeapon(this);
                isEquipped = true;

                playerAmmoInv = other.GetComponent<PlayerAmmoInventory>() ?? other.GetComponentInParent<PlayerAmmoInventory>();
            }
        }
    }
}
