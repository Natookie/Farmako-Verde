using UnityEngine;
using System.Collections;
using System.Collections.Generic;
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
    [Space(10)]
    [SerializeField] private UIBlock2D expFill;
    [SerializeField] private UIBlock2D expDelayFill;
    [SerializeField] private TextBlock expText;
    [SerializeField] private TextBlock levelText;

    [Header("DEATH")]
    [SerializeField] private GameObject deathPanel;
    [SerializeField] private CoreButton respawnButton;

    [Header("ANIMATION")]
    [SerializeField] private float delayHoldTime = 0.25f;
    [SerializeField] private float fillLerpDuration = 0.4f;

    [Header("REFERENCES")]
    [SerializeField] private PlayerCombat playerCombat;

    private readonly Queue<(float current, float next, ExpChangeKind kind)> expQueue = new Queue<(float, float, ExpChangeKind)>();
    private Coroutine expDrainRoutine;

    private float healthAnimTarget;
    private bool healthAnimRunning;
    private bool healthAnimIsGain;

    void Awake(){
        respawnButton.OnClick.AddListener(OnRespawnButton);
    }

    #region STAMINA & HEALTH
    public void UpdateStamina(float stamina, float maxStamina){
        float fillAmount = Mathf.Clamp01(stamina / maxStamina);
        staminaContainer.SetActive(fillAmount < 1);

        float fillAngle = Mathf.Lerp(-150f, -360f, fillAmount);
        staminaFill.RadialFill.FillAngle = fillAngle;
    }

    public void UpdateHealth(float health, float maxHealth, HealthChangeKind kind){
        float targetFill = Mathf.Clamp01(health / maxHealth);
        healthText.Text = $"{health:F0}/{maxHealth:F0}";

        switch(kind){
            case HealthChangeKind.Regen:
                ApplyHealthRegen(targetFill);
                return;

            case HealthChangeKind.MaxChanged:
            case HealthChangeKind.Load:
                SnapHealth(targetFill);
                return;

            case HealthChangeKind.Damage:
            case HealthChangeKind.Heal:
                AnimateHealth(targetFill);
                return;
        }
    }

    void ApplyHealthRegen(float targetFill){
        if(healthAnimRunning) return;
        float current = healthFill.Size.X.Percent;
        healthFill.Size.X.Percent = Mathf.MoveTowards(current, targetFill, Time.deltaTime / fillLerpDuration);
    }

    void SnapHealth(float targetFill){
        if(healthAnimRunning) return;
        healthFill.Size.X.Percent = targetFill;
        if(healthDelayFill != null) healthDelayFill.Size.X.Percent = 0f;
    }

    void AnimateHealth(float targetFill){
        float currentFill = healthFill.Size.X.Percent;
        if(Mathf.Approximately(targetFill, currentFill)) return;

        StopCoroutine(nameof(HealthSequence));
        healthAnimIsGain = targetFill > currentFill;
        healthAnimRunning = true;
        healthAnimTarget = targetFill;
        StartCoroutine(HealthSequence());
    }

    IEnumerator HealthSequence(){
        float startFill = healthFill.Size.X.Percent;
        bool isGain = healthAnimIsGain;

        if(isGain){
            float gainedAbs = healthAnimTarget - startFill;
            healthFill.Size.X.Percent = healthAnimTarget;
            if(healthDelayFill != null)
                healthDelayFill.Size.X.Percent = healthAnimTarget > 0.0001f ? gainedAbs / healthAnimTarget : 0f;

            yield return new WaitForSeconds(delayHoldTime);

            float t = 0f;
            while(t < 1f){
                t += Time.deltaTime / fillLerpDuration;
                float e = Mathf.SmoothStep(0f, 1f, t);
                float ghost = Mathf.Lerp(gainedAbs, 0f, e);

                if(healthDelayFill != null)
                    healthDelayFill.Size.X.Percent = healthAnimTarget > 0.0001f ? ghost / healthAnimTarget : 0f;

                yield return null;
            }
        }else{
            float lostAbs = startFill - healthAnimTarget;
            if(healthDelayFill != null)
                healthDelayFill.Size.X.Percent = startFill > 0.0001f ? lostAbs / startFill : 0f;

            yield return new WaitForSeconds(delayHoldTime);

            float t = 0f;
            while(t < 1f){
                t += Time.deltaTime / fillLerpDuration;
                float e = Mathf.SmoothStep(0f, 1f, t);

                float newFill = Mathf.Lerp(startFill, healthAnimTarget, e);
                float newLost = Mathf.Lerp(lostAbs, 0f, e);

                healthFill.Size.X.Percent = newFill;
                if(healthDelayFill != null)
                    healthDelayFill.Size.X.Percent = newFill > 0.0001f ? newLost / newFill : 0f;

                yield return null;
            }
        }

        healthFill.Size.X.Percent = healthAnimTarget;
        if(healthDelayFill != null) healthDelayFill.Size.X.Percent = 0f;
        healthAnimRunning = false;
    }
    #endregion

    #region EXP
    public void UpdateExp(float currentExp, float expToNext, ExpChangeKind kind){
        if(expText != null) expText.Text = $"{Mathf.FloorToInt(currentExp)}/{Mathf.FloorToInt(expToNext)}";

        if(kind == ExpChangeKind.Load){
            if(expDrainRoutine != null){
                StopCoroutine(expDrainRoutine);
                expDrainRoutine = null;
            }
            expQueue.Clear();
            float targetFill = expToNext > 0f ? Mathf.Clamp01(currentExp / expToNext) : 0f;
            expFill.Size.X.Percent = targetFill;
            if(expDelayFill != null) expDelayFill.Size.X.Percent = 0f;
            return;
        }

        expQueue.Enqueue((currentExp, expToNext, kind));

        if(expDrainRoutine == null) expDrainRoutine = StartCoroutine(DrainExpQueue());
    }

    IEnumerator DrainExpQueue(){
        while(expQueue.Count > 0){
            var (currentExp, expToNext, kind) = expQueue.Dequeue();

            float targetFill = expToNext > 0f ? Mathf.Clamp01(currentExp / expToNext) : 0f;
            float currentFill = expFill != null ? expFill.Size.X.Percent : 0f;

            if(Mathf.Approximately(targetFill, currentFill)) continue;

            if(kind == ExpChangeKind.LevelReset){
                yield return StartCoroutine(ExpResetSequence(currentFill, targetFill));
                continue;
            }

            yield return StartCoroutine(ExpSequence(currentFill, targetFill));
        }

        expDrainRoutine = null;
    }

    IEnumerator ExpResetSequence(float startFill, float targetFill){
        if(expDelayFill != null) expDelayFill.Size.X.Percent = 0f;

        float t = 0f;
        while(t < 1f){
            t += Time.deltaTime / fillLerpDuration;
            float e = Mathf.SmoothStep(0f, 1f, t);
            if(expFill != null) expFill.Size.X.Percent = Mathf.Lerp(startFill, targetFill, e);
            yield return null;
        }

        if(expFill != null) expFill.Size.X.Percent = targetFill;
        if(expDelayFill != null) expDelayFill.Size.X.Percent = 0f;
    }

    IEnumerator ExpSequence(float startFill, float targetFill){
        bool isGain = targetFill > startFill;

        if(isGain){
            float gainedAbs = targetFill - startFill;
            expFill.Size.X.Percent = targetFill;
            if(expDelayFill != null)
                expDelayFill.Size.X.Percent = targetFill > 0.0001f ? gainedAbs / targetFill : 0f;

            yield return new WaitForSeconds(delayHoldTime);

            float t = 0f;
            while(t < 1f){
                t += Time.deltaTime / fillLerpDuration;
                float e = Mathf.SmoothStep(0f, 1f, t);
                float ghost = Mathf.Lerp(gainedAbs, 0f, e);

                if(expDelayFill != null)
                    expDelayFill.Size.X.Percent = targetFill > 0.0001f ? ghost / targetFill : 0f;

                yield return null;
            }
        }else{
            float lostAbs = startFill - targetFill;
            if(expDelayFill != null)
                expDelayFill.Size.X.Percent = startFill > 0.0001f ? lostAbs / startFill : 0f;

            yield return new WaitForSeconds(delayHoldTime);

            float t = 0f;
            while(t < 1f){
                t += Time.deltaTime / fillLerpDuration;
                float e = Mathf.SmoothStep(0f, 1f, t);

                float newFill = Mathf.Lerp(startFill, targetFill, e);
                float newLost = Mathf.Lerp(lostAbs, 0f, e);

                expFill.Size.X.Percent = newFill;
                if(expDelayFill != null)
                    expDelayFill.Size.X.Percent = newFill > 0.0001f ? newLost / newFill : 0f;

                yield return null;
            }
        }

        expFill.Size.X.Percent = targetFill;
        if(expDelayFill != null) expDelayFill.Size.X.Percent = 0f;
    }

    public void UpdateLevel(int level){
        if(levelText != null) levelText.Text = level.ToString();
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