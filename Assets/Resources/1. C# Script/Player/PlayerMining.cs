using UnityEngine;
using UnityEngine.InputSystem;
using NaughtyAttributes;

public class PlayerMining : MonoBehaviour
{
    [Header("MINING STATS")]
    [SerializeField] private float miningDamage = 10f;
    [SerializeField] private float miningCooldown = 0.5f;
    [SerializeField] private float miningRange = 1.2f;
    [SerializeField] private float miningRadius = 0.6f;

    [Header("QUICK DEBUG")]
    [SerializeField] private bool enableDebugInfo = true;
    [ShowIf("enableDebugInfo")] public float cooldownTimer;
    [ShowIf("enableDebugInfo")] public Vector2 aimDirection;
    [ShowIf("enableDebugInfo")] public Vector2 hitPoint;

    private Transform player;

    void Awake() => player = transform;
    void Update(){
        if(!IsPickaxeActive()) return;

        cooldownTimer -= Time.deltaTime;
        if(cooldownTimer > 0f) return;

        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen) return;

        Vector2 dir = GetAimDirection();
        aimDirection = dir;

        if(Mouse.current.leftButton.isPressed)
            TryMine(dir);
    }

    bool IsPickaxeActive(){
        if(InventoryUI.Instance == null) return false;
        ItemData tool = InventoryUI.Instance.GetActiveToolItem();
        return tool != null && tool.toolType == ToolType.Pickaxe;
    }

    Vector2 GetAimDirection(){
        Vector3 mousePos = Mouse.current.position.ReadValue();
        mousePos.z = 0f;
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(mousePos);
        return ((Vector2)worldPos - (Vector2)transform.position).normalized;
    }

    void TryMine(Vector2 dir){
        Vector2 center = (Vector2)transform.position + dir * miningRange;
        hitPoint = center;

        Collider2D[] hits = Physics2D.OverlapCircleAll(center, miningRadius);

        foreach(Collider2D hit in hits){
            if(hit.gameObject == gameObject) continue;

            IMineable target = hit.GetComponent<IMineable>();
            if(target != null){
                target.TakeDamage(miningDamage);
                cooldownTimer = miningCooldown;
                return;
            }
        }

        cooldownTimer = miningCooldown;
    }

    void OnDrawGizmosSelected(){
        if(!Application.isPlaying) return;
        if(!IsPickaxeActive()) return;

        Vector2 dir = aimDirection != Vector2.zero ? aimDirection : Vector2.right;
        Vector2 center = (Vector2)transform.position + dir * miningRange;

        Gizmos.color = new Color(1f, 0.6f, 0f, 0.6f);
        Gizmos.DrawWireSphere(center, miningRadius);
    }
}