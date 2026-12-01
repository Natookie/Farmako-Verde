using UnityEngine;
using NaughtyAttributes;

public class PlayerStamina : MonoBehaviour
{
    [Header("RUNTIME STATS")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float dashCost = 25f;
    [SerializeField] private float sprintDrainRate = 15f;
    [SerializeField] private float regenRate = 10f;
    [SerializeField] private float regenDelay = 1f;

    [Header("QUICK DEBUG")]
    [ReadOnly] public float stamina;
    [ReadOnly] public float regenTimer;

    public float MaxStamina => maxStamina;
    public float DashCost => dashCost;

    public event System.Action<float, float> OnStaminaChanged;

    [Button("Load Base Stats", EButtonEnableMode.Always)]
    public void LoadBaseStats(){
        if(GameAssets.Instance == null || GameAssets.Instance.playerStats == null) return;

        PlayerStats s = GameAssets.Instance.playerStats;
        maxStamina = s.maxStamina;
        dashCost = s.dashCost;
        sprintDrainRate = s.sprintDrainRate;
        regenRate = s.regenRate;
        regenDelay = s.regenDelay;
    }

    void Awake(){
        LoadBaseStats();
    }

    void Start(){
        stamina = maxStamina;
        OnStaminaChanged?.Invoke(stamina, maxStamina);
    }

    public bool CanDash() => stamina >= dashCost;

    public void ConsumeDash(){
        stamina = Mathf.Max(0f, stamina - dashCost);
        regenTimer = regenDelay;
        OnStaminaChanged?.Invoke(stamina, maxStamina);
    }

    public void DrainSprint(float dt){
        stamina = Mathf.Max(0f, stamina - sprintDrainRate * dt);
        regenTimer = regenDelay;
        OnStaminaChanged?.Invoke(stamina, maxStamina);
    }

    public void TickRegen(float dt){
        regenTimer -= dt;
        if(regenTimer > 0f) return;

        stamina = Mathf.Min(maxStamina, stamina + regenRate * dt);
        OnStaminaChanged?.Invoke(stamina, maxStamina);
    }

    public bool IsEmpty() => stamina <= 0f;
}