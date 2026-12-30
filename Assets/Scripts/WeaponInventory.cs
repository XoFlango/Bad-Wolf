using UnityEngine;

public class WeaponInventory : MonoBehaviour
{
    public WeaponController[] weaponSlots = new WeaponController[3];

    void Start()
    {
        if (weaponSlots == null || weaponSlots.Length != 3)
        {
            weaponSlots = new WeaponController[3];
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) EquipWeapon(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) EquipWeapon(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) EquipWeapon(2);
    }

    public void EquipWeapon(int index)
    {
        if (index < 0 || index >= weaponSlots.Length) return;
        if (weaponSlots[index] == null) return;

        foreach (var w in weaponSlots)
        {
            if (w != null) w.gameObject.SetActive(false);
        }

        weaponSlots[index].gameObject.SetActive(true);
    }

    public void CollectWeapon(WeaponController newWeapon)
    {
        if (newWeapon == null) return;
        if (weaponSlots == null || weaponSlots.Length == 0)
            weaponSlots = new WeaponController[3];

        int slotIndex = ResolveTargetSlot(newWeapon);
        WeaponController existing = weaponSlots[slotIndex];
        if (existing != null && existing != newWeapon)
        {
            existing.PerformDrop(transform.position + Vector3.down * 1.15f);
        }

        weaponSlots[slotIndex] = newWeapon;

        newWeapon.transform.SetParent(transform);
        newWeapon.transform.localPosition = Vector3.zero;
        newWeapon.transform.localRotation = Quaternion.identity;

        EquipWeapon(slotIndex);
    }

    private int ResolveTargetSlot(WeaponController newWeapon)
    {
        for (int i = 0; i < weaponSlots.Length; i++)
        {
            if (weaponSlots[i] != null && weaponSlots[i].weaponType == newWeapon.weaponType)
                return i;
        }

        int nativeIndex = (int)newWeapon.weaponType;
        if (nativeIndex >= 0 && nativeIndex < weaponSlots.Length && weaponSlots[nativeIndex] == null)
            return nativeIndex;

        for (int i = 0; i < weaponSlots.Length; i++)
        {
            if (weaponSlots[i] == null)
                return i;
        }

        for (int i = 0; i < weaponSlots.Length; i++)
        {
            if (weaponSlots[i] != null && weaponSlots[i].gameObject.activeSelf)
                return i;
        }

        return 0;
    }

    public void RemoveWeaponFromInventory(WeaponController weaponToRemove)
    {
        for (int i = 0; i < weaponSlots.Length; i++)
        {
            if (weaponSlots[i] == weaponToRemove)
            {
                weaponSlots[i] = null;
                return;
            }
        }
    }
}
