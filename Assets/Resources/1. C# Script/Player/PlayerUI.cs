using UnityEngine;
using Nova;

public class PlayerUI : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private UIBlock2D staminaFill;

    public void UpdateStamina(float stamina, float maxStamina){
        float fillAmount = Mathf.Clamp01(stamina / maxStamina);
        staminaFill.Size.X.Percent = fillAmount;
    }
}
