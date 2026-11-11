using UnityEngine;
using System.Collections;
using Nova;

public class PlayerUI : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private UIBlock2D staminaFill;
    [Space(10)]
    [SerializeField] private UIBlock2D healthFill;
    [SerializeField] private UIBlock2D healthDelayFill;

    private float currentFill = 1f;

    public void UpdateStamina(float stamina, float maxStamina){
        float fillAmount = Mathf.Clamp01(stamina / maxStamina);
        staminaFill.Size.X.Percent = fillAmount;
    }

    public void UpdateHealth(float health, float maxHealth){
        float targetFill = Mathf.Clamp01(health / maxHealth);
        if(Mathf.Approximately(targetFill, currentFill)) return;

        StopAllCoroutines();
        StartCoroutine(HealthSequence(targetFill));
    }

    IEnumerator HealthSequence(float targetFill){
        bool isDamage = targetFill < currentFill;

        if(isDamage){
            float lostAbs = currentFill - targetFill;
            healthDelayFill.Size.X.Percent = lostAbs / currentFill;

            yield return new WaitForSeconds(0.25f);

            float startHealth = healthFill.Size.X.Percent;
            float startLostAbs = currentFill - targetFill;
            float t = 0f;

            while (t < 1f){
                t += Time.deltaTime / 0.4f;
                float e = Mathf.SmoothStep(0f, 1f, t);

                float newHealth = Mathf.Lerp(startHealth, targetFill, e);
                float newLostAbs = Mathf.Lerp(startLostAbs, 0f, e);

                healthFill.Size.X.Percent = newHealth;
                healthDelayFill.Size.X.Percent = newHealth > 0.0001f ? newLostAbs / newHealth : 0f;
                yield return null;
            }
        }else{
            float startHealth = healthFill.Size.X.Percent;
            float t = 0f;

            while (t < 1f){
                t += Time.deltaTime / 0.4f;
                float e = Mathf.SmoothStep(0f, 1f, t);
                healthFill.Size.X.Percent = Mathf.Lerp(startHealth, targetFill, e);
                yield return null;
            }
        }

        healthFill.Size.X.Percent = targetFill;
        healthDelayFill.Size.X.Percent = 0f;
        currentFill = targetFill;
    }
}