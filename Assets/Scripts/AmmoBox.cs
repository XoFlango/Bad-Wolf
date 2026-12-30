using UnityEngine;

public class AmmoBox : MonoBehaviour
{
    [Header("Configuração")]
    public WeaponType ammoType;
    public int ammoAmount = 30;
    public bool autoReloadActiveEmptyWeapon = true;

    [Header("Áudio (Opcional)")]
    public AudioClip pickupSound;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        PlayerAmmoInventory ammoInventory = collision.GetComponent<PlayerAmmoInventory>()
            ?? collision.GetComponentInParent<PlayerAmmoInventory>();

        if (ammoInventory == null) return;

        ammoInventory.AddAmmo(ammoType, ammoAmount);

        if (pickupSound != null)
        {
            AudioSource playerAudio = collision.GetComponent<AudioSource>()
                ?? collision.GetComponentInParent<AudioSource>();
            if (playerAudio != null)
                playerAudio.PlayOneShot(pickupSound, 0.7f);
            else
                AudioSource.PlayClipAtPoint(pickupSound, transform.position, 0.7f);
        }

        if (autoReloadActiveEmptyWeapon)
        {
            WeaponInventory inv = collision.GetComponent<WeaponInventory>()
                ?? collision.GetComponentInParent<WeaponInventory>();
            if (inv != null && inv.weaponSlots != null)
            {
                foreach (WeaponController weapon in inv.weaponSlots)
                {
                    if (weapon != null && weapon.gameObject.activeInHierarchy &&
                        weapon.weaponType == ammoType && weapon.currentAmmo <= 0)
                    {
                        weapon.TryReload();
                    }
                }
            }
        }

        Destroy(gameObject);
    }
}
