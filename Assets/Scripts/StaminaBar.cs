using UnityEngine;
using UnityEngine.UI;

public class StaminaBar : MonoBehaviour
{
    [Header("Referencias")]
    public Image staminaBarFill;

    [Header("Cores")]
    public Color fullColor = new Color(0.25f, 0.80f, 0.96f, 1f);
    public Color lowColor = new Color(0.95f, 0.56f, 0.22f, 1f);

    public void UpdateStaminaUI(float currentStamina, float maxStamina)
    {
        if (staminaBarFill == null || maxStamina <= 0f) return;

        float percentage = Mathf.Clamp01(currentStamina / maxStamina);
        staminaBarFill.fillAmount = percentage;
        staminaBarFill.color = percentage > 0.25f ? fullColor : lowColor;
    }
}
