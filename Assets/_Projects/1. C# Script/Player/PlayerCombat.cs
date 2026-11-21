using UnityEngine;
using UnityEngine.InputSystem;
using NaughtyAttributes;
using System.Collections;

public class PlayerCombat : MonoBehaviour, IDamageable
{
    [Header("STATS")]
    [SerializeField] private float health;
    [SerializeField] private float maxHealth;
    [SerializeField] private float defend;
    [Space(10)]
    [SerializeField] private float damage;
    [SerializeField] private float attackSpeed;
    [SerializeField] private float critRate;
    [Space(10)]
    [SerializeField] private float critDamage;
    [SerializeField] private float movementSpeed;

    [Header("RANGED")]
    [SerializeField] private PlayerProjectile projectilePrefab;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float baseFireCooldown;

    [Header("QUICK DEBUG")]
    [SerializeField] private bool enableDebugInfo = true;
    [ShowIf("enableDebugInfo")] public bool isDead;
    [ShowIf("enableDebugInfo")] public float fireCooldownTimer;
    [ShowIf("enableDebugInfo")] public Vector2 aimDirection;

    [Header("REFERENCES")]
    [SerializeField] private PlayerLogic playerLogic;

    private bool iframe;
    public event System.Action<float, float> OnHealthChanged;

    [Button("Reset Value", EButtonEnableMode.Always)]
    public void ResetValue(){
        maxHealth = 100f;
        defend = 10f;
        critRate = 0.1f;
        critDamage = 1.5f;
        movementSpeed = 1f;
        attackSpeed = 1f;
        damage = 10f;

        baseFireCooldown = 0.3f;
    }

    void Awake(){
        playerLogic ??= GetComponent<PlayerLogic>();
        isDead = false;
        fireCooldownTimer = 0f;
    }

    void Start(){
        health = maxHealth;
        OnHealthChanged?.Invoke(health, maxHealth);
    }

    void Update(){
        if(InventoryUI.Instance.GetActiveToolItem().toolType != ToolType.Staff) return;

        fireCooldownTimer -= Time.deltaTime;
        if(isDead) return;
        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen) return;

        HandleAim();
        HandleAttack();
    }

    void HandleAim(){
        if(Mouse.current == null || Camera.main == null) return;

        Plane groundPlane = new Plane(Vector3.up, transform.position);
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        if(!groundPlane.Raycast(ray, out float dist)) return;

        Vector3 worldPos = ray.GetPoint(dist);
        Vector3 dir = worldPos - transform.position;
        dir.y = 0f;
        if(dir.sqrMagnitude < 0.0001f) return;

        aimDirection = new Vector2(dir.x, dir.z).normalized;
    }

    void HandleAttack(){
        if(!Mouse.current.leftButton.isPressed) return;
        if(fireCooldownTimer > 0f) return;

        Fire();
    }

    void Fire(){
        if(projectilePrefab == null){
            Debug.LogWarning("No projectile prefab assigned!");
            return;
        }

        Vector3 spawnPos = firePoint != null ? firePoint.position : transform.position;

        PlayerProjectile proj = ProjectilePool.Instance.Get(projectilePrefab, spawnPos);
        if(proj == null) return;

        float finalDamage = RollDamage();
        bool isCrit = finalDamage > damage;

        proj.Setup(aimDirection, finalDamage, isCrit);
        fireCooldownTimer = GetFireCooldown();
    }

    float RollDamage(){
        float rolled = damage;
        bool crit = Random.value < critRate;
        if(crit) rolled *= critDamage;
        return rolled;
    }

    float GetFireCooldown() => baseFireCooldown / Mathf.Max(0.01f, attackSpeed);

    #region HEALTH
    public void TakeDamage(float amount){
        OnHealthChanged?.Invoke(health, maxHealth);
        if(isDead) return;
        if(playerLogic != null && isInvincible) return;

        StartCoroutine(IFrame(.75f));
        amount *= 1 - (defend / 100);
        health -= amount;
        health = Mathf.Max(0f, health);

        if(health <= 0f) Die();
    }
    IEnumerator IFrame(float s){
        iframe = true;
        yield return new WaitForSeconds(s);
        iframe = false;
    }
    bool isInvincible => playerLogic.IsInvincible() || iframe;

    public void Heal(float amount){
        if(isDead) return;
        health = Mathf.Min(maxHealth, health + amount);
    }

    void Die(){
        isDead = true;
        Debug.Log("Player died.");
    }
    #endregion

    #region GETTERS
    public float Health => health;
    public float MaxHealth => maxHealth;
    public float CritRate => critRate;
    public float CritDamage => critDamage;
    public float MovementSpeed => movementSpeed;
    public float AttackSpeed => attackSpeed;
    public float Damage => damage;
    public bool IsDead => isDead;
    #endregion
}