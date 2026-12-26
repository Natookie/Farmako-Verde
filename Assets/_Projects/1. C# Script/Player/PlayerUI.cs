using UnityEngine;
using System.Collections;
using Nova;

public class PlayerUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject staminaContainer;
    [SerializeField] private UIBlock2D staminaFill;
    [Space(10)]
    [SerializeField] private UIBlock2D healthFill;
    [SerializeField] private UIBlock2D healthDelayFill;
    [SerializeField] private TextBlock healthText;

    [Header("DEATH")]
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private CoreButton respawnButton;

    [Header("ANIMATION")]
    [SerializeField] private float delayHoldTime = 0.25f;
    [SerializeField] private float fillLerpDuration = 0.4f;

    [Header("REFERENCES")]
    [SerializeField] private PlayerCombat playerCombat;

    void Awake(){
        respawnButton.OnClick.AddListener(OnRespawnButton);
    }

    #region STAMINA & HEALTH
    public void UpdateStamina(float stamina, float maxStamina){
        float fillAmount = Mathf.Clamp01(stamina / maxStamina);
        staminaContainer.SetActive(fillAmount < 1);
        staminaFill.Size.X.Percent = fillAmount;
    }

    public void UpdateHealth(float health, float maxHealth){
        float targetFill = Mathf.Clamp01(health / maxHealth);

        float currentFill = healthFill.Size.X.Percent;
        healthText.Text = $"{health:F0}/{maxHealth:F0}";
        if(Mathf.Approximately(targetFill, currentFill)) return;

        StopAllCoroutines();
        StartCoroutine(HealthSequence(currentFill, targetFill));
    }

    IEnumerator HealthSequence(float startFill, float targetFill){
        bool isDamage = targetFill < startFill;

        if(isDamage){
            float lostAbs = startFill - targetFill;
            healthDelayFill.Size.X.Percent = startFill > 0.0001f ? lostAbs / startFill : 0f;

            yield return new WaitForSeconds(delayHoldTime);

            float t = 0f;
            while(t < 1f){
                t += Time.deltaTime / fillLerpDuration;
                float e = Mathf.SmoothStep(0f, 1f, t);

                float newHealth = Mathf.Lerp(startFill, targetFill, e);
                float newLostAbs = Mathf.Lerp(lostAbs, 0f, e);

                healthFill.Size.X.Percent = newHealth;
                healthDelayFill.Size.X.Percent = newHealth > 0.0001f
                    ? newLostAbs / newHealth
                    : 0f;

                yield return null;
            }
        }else{
            healthDelayFill.Size.X.Percent = 0f;

            float t = 0f;
            while(t < 1f){
                t += Time.deltaTime / fillLerpDuration;
                float e = Mathf.SmoothStep(0f, 1f, t);

                healthFill.Size.X.Percent = Mathf.Lerp(startFill, targetFill, e);
                yield return null;
            }
        }

        healthFill.Size.X.Percent = targetFill;
        healthDelayFill.Size.X.Percent = 0f;
    }
    #endregion

    #region DEATH PANEL
    public void ShowDeathPanel(bool value) => deathPanel.SetActive(value);
    void OnRespawnButton(){
        if(RegionManager.Instance != null) RegionManager.Instance.Goto_House();
        playerCombat.isDead = false;
        playerCombat.MaxHeal();
        
        ShowDeathPanel(false);
        CameraController.Instance.SetTargetOffset(Vector3.zero, 1f);
    }
    #endregion
}