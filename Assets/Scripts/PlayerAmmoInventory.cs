using UnityEngine;
using System;
using System.Collections.Generic;

public class PlayerAmmoInventory : MonoBehaviour
{
    private Dictionary<WeaponType, int> ammoPouch = new Dictionary<WeaponType, int>();

    void Awake()
    {
        EnsureAllTypes();
    }

    private void EnsureAllTypes()
    {
        foreach (WeaponType type in Enum.GetValues(typeof(WeaponType)))
        {
            if (!ammoPouch.ContainsKey(type))
                ammoPouch.Add(type, 0);
        }
    }

    public void AddAmmo(WeaponType type, int amount)
    {
        EnsureAllTypes();
        ammoPouch[type] += amount;
        Debug.Log($"Guardou {amount} balas de {type}. Total no bolso: {ammoPouch[type]}");
    }

    public int TakeAmmo(WeaponType type, int amountWanted)
    {
        if (!ammoPouch.ContainsKey(type)) return 0;

        int currentReserve = ammoPouch[type];

        if (currentReserve >= amountWanted)
        {
            ammoPouch[type] -= amountWanted;
            return amountWanted;
        }
        else
        {
            ammoPouch[type] = 0;
            return currentReserve;
        }
    }

    public int GetAmmoCount(WeaponType type)
    {
        return ammoPouch.ContainsKey(type) ? ammoPouch[type] : 0;
    }
}
