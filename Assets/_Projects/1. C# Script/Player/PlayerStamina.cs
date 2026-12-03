using UnityEngine;
using NaughtyAttributes;

public class PlayerStamina : MonoBehaviour
{
    [Header("QUICK DEBUG")]
    [ReadOnly] public float stamina;
    [ReadOnly] public float regenTimer;

    private PlayerStats stats;
    public event System.Action<float, float> OnStaminaChanged;

    public float MaxStamina => stats != null ? stats.maxStamina : 0f;
    public float DashCost => stats != null ? stats.dashCost : 0f;

    void Start(){
        if(PlayerStatsProvider.Instance != null){
            stats = PlayerStatsProvider.Instance.Stats;
            PlayerStatsProvider.Instance.OnStatsChanged += HandleStatsChanged;
        }

        if(stats != null){
            stamina = stats.maxStamina;
            OnStaminaChanged?.Invoke(stamina, stats.maxStamina);
        }
    }

    void OnDestroy(){
        if(PlayerStatsProvider.Instance != null)
            PlayerStatsProvider.Instance.OnStatsChanged -= HandleStatsChanged;
    }

    void HandleStatsChanged(){
        stats = PlayerStatsProvider.Instance.Stats;
        stamina = Mathf.Min(stamina, stats.maxStamina);
        OnStaminaChanged?.Invoke(stamina, stats.maxStamina);
    }

    public bool CanDash() => stats != null && stamina >= stats.dashCost;

    public void ConsumeDash(){
        if(stats == null) return;
        stamina = Mathf.Max(0f, stamina - stats.dashCost);
        regenTimer = stats.regenDelay;
        OnStaminaChanged?.Invoke(stamina, stats.maxStamina);
    }

    public void DrainSprint(float dt){
        if(stats == null) return;
        stamina = Mathf.Max(0f, stamina - stats.sprintDrainRate * dt);
        regenTimer = stats.regenDelay;
        OnStaminaChanged?.Invoke(stamina, stats.maxStamina);
    }

    public void TickRegen(float dt){
        if(stats == null) return;
        regenTimer -= dt;
        if(regenTimer > 0f) return;

        stamina = Mathf.Min(stats.maxStamina, stamina + stats.regenRate * dt);
        OnStaminaChanged?.Invoke(stamina, stats.maxStamina);
    }

    public bool IsEmpty() => stamina <= 0f;
}