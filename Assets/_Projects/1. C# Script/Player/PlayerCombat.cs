using UnityEngine;
using UnityEngine.InputSystem;
using NaughtyAttributes;
using System.Collections;

public enum HealthChangeKind { Damage, Heal, Regen, MaxChanged, Load }

public class PlayerCombat : MonoBehaviour, IDamageable
{
    [Header("RUNTIME STATS")]
    [SerializeField] private float health;

    [Header("REGEN")]
    [SerializeField] private float regenDelay = 5f;
    [SerializeField] private float regenPercentPerSecond = 0.02f;

    [Header("RANGED")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private float spawnOffset = 0.6f;

    #pragma warning disable CS0414
    [Header("QUICK DEBUG")]
    [SerializeField] private bool enableDebugInfo = true;
    [ShowIf("enableDebugInfo")] public bool isDead;
    [ShowIf("enableDebugInfo")] public float fireCooldownTimer;
    [ShowIf("enableDebugInfo")] public Vector2 aimDirection;
    [ShowIf("enableDebugInfo")] public float timeSinceLastDamage;
    #pragma warning restore CS0414

    [Header("REFERENCES")]
    [SerializeField] private PlayerLogic playerLogic;
    [SerializeField] private PlayerUI playerUI;

    private bool iframe;
    private PlayerStats stats;
    public event System.Action<float, float, HealthChangeKind> OnHealthChanged;
    public event System.Action OnDied;

    void Awake(){
        playerLogic ??= GetComponent<PlayerLogic>();
        isDead = false;
        fireCooldownTimer = 0f;
        timeSinceLastDamage = float.MaxValue;
    }

    void Start(){
        if(PlayerStatsProvider.Instance != null){
            stats = PlayerStatsProvider.Instance.Stats;
            PlayerStatsProvider.Instance.OnStatsChanged += HandleStatsChanged;
        }

        if(stats != null){
            health = stats.maxHealth;
            OnHealthChanged?.Invoke(health, stats.maxHealth, HealthChangeKind.Load);
        }
    }

    void OnDestroy(){
        if(PlayerStatsProvider.Instance != null)
            PlayerStatsProvider.Instance.OnStatsChanged -= HandleStatsChanged;
    }

    void HandleStatsChanged(){
        stats = PlayerStatsProvider.Instance.Stats;
        health = Mathf.Min(health, stats.maxHealth);
        OnHealthChanged?.Invoke(health, stats.maxHealth, HealthChangeKind.MaxChanged);
    }

    void Update(){
        TickRegen();

        fireCooldownTimer -= Time.deltaTime;

        if(stats == null) return;
        if(isDead) return;

        HandleAim();
    }

    void TickRegen(){
        if(isDead) return;
        if(stats == null) return;
        if(health >= stats.maxHealth) return;

        if(RegionManager.Instance != null && RegionManager.Instance.RegionIsActive("cave"))
            return;

        timeSinceLastDamage += Time.deltaTime;
        if(timeSinceLastDamage < regenDelay) return;

        float regenAmount = stats.maxHealth * regenPercentPerSecond * Time.deltaTime;
        health = Mathf.Min(stats.maxHealth, health + regenAmount);
        OnHealthChanged?.Invoke(health, stats.maxHealth, HealthChangeKind.Regen);
    }

    void HandleAim(){
        if(Camera.main == null) return;

        bool cursorLocked = playerLogic != null && playerLogic.IsTpsMode();

        if(cursorLocked) HandleAimCameraForward();
        else             HandleAimCursor();
    }

    void HandleAimCursor(){
        if(Mouse.current == null) return;

        Plane groundPlane = new Plane(Vector3.up, transform.position);
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if(!groundPlane.Raycast(ray, out float dist)) return;

        Vector3 worldPos = ray.GetPoint(dist);
        Vector3 dir = worldPos - transform.position;
        dir.y = 0f;
        if(dir.sqrMagnitude < 0.0001f) return;

        aimDirection = new Vector2(dir.x, dir.z).normalized;
    }

    void HandleAimCameraForward(){
        Transform cam = Camera.main.transform;

        Vector3 camForward = cam.forward;
        camForward.y = 0f;

        if(camForward.sqrMagnitude < 0.0001f){
            Vector3 flat = transform.position - cam.position;
            flat.y = 0f;
            if(flat.sqrMagnitude < 0.0001f) return;
            camForward = flat;
        }

        camForward.Normalize();
        aimDirection = new Vector2(camForward.x, camForward.z).normalized;
    }

    public void TryFire(){
        if(stats == null) return;
        if(isDead) return;
        if(fireCooldownTimer > 0f) return;

        if(InventoryUI.Instance == null) return;

        ItemData activeTool = InventoryUI.Instance.GetActiveToolItem();
        if(activeTool == null || activeTool.toolType != ToolType.Staff) return;

        Fire();
    }

    void Fire(){
        if(projectilePrefab == null) return;

        Vector3 aim3 = new Vector3(aimDirection.x, 0f, aimDirection.y);
        Vector3 spawnPos = transform.position + aim3 * spawnOffset;

        PlayerProjectile proj = UniversalPool.Instance.Get<PlayerProjectile>(projectilePrefab, spawnPos);
        if(proj == null) return;

        float finalDamage = RollDamage(out bool isCrit);
        proj.Setup(aimDirection, finalDamage, isCrit);
        fireCooldownTimer = GetFireCooldown();
    }

    float RollDamage(out bool isCrit){
        isCrit = Random.value < stats.critRate;
        return isCrit ? stats.damage * stats.critDamage : stats.damage;
    }

    float GetFireCooldown() => stats.baseFireCooldown / Mathf.Max(0.01f, stats.attackSpeed);

    #region HEALTH
    public void TakeDamage(float amount){
        if(isDead) return;
        if(isInvincible) return;
        if(stats == null) return;

        StartCoroutine(IFrame(.75f));
        float defendClamped = Mathf.Clamp(stats.defend, 0f, 90f);
        amount *= 1f - (defendClamped / 100f);
        health = Mathf.Max(0f, health - amount);
        timeSinceLastDamage = 0f;

        if(CaveRunStats.Instance != null)
            CaveRunStats.Instance.AddDamageTaken(amount);

        OnHealthChanged?.Invoke(health, stats.maxHealth, HealthChangeKind.Damage);

        if(health <= 0f) Die();
    }

    IEnumerator IFrame(float s){
        iframe = true;
        yield return new WaitForSeconds(s);
        iframe = false;
    }

    bool isInvincible => iframe || (playerLogic != null && playerLogic.IsInvincible());

    public void Heal(float amount){
        if(isDead) return;
        if(stats == null) return;
        health = Mathf.Min(stats.maxHealth, health + amount);
        OnHealthChanged?.Invoke(health, stats.maxHealth, HealthChangeKind.Heal);
    }
    public void MaxHeal() => Heal(MaxHealth);

    void Die(){
        if(isDead) return;
        isDead = true;

        if(CaveRunStats.Instance != null) CaveRunStats.Instance.DiscardLoot();

        OnDied?.Invoke();
        CameraController.Instance.SetTargetOffset(new Vector3(0f, 20f, 0f), 6f);
        playerUI.ShowDeathPanel(true);
    }
    #endregion

    #region GETTERS
    public float Health => health;
    public float MaxHealth => stats != null ? stats.maxHealth : 0f;
    public float CritRate => stats != null ? stats.critRate : 0f;
    public float CritDamage => stats != null ? stats.critDamage : 0f;
    public float AttackSpeed => stats != null ? stats.attackSpeed : 0f;
    public float Damage => stats != null ? stats.damage : 0f;
    public bool IsDead => isDead;
    #endregion
}