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

    #pragma warning disable CS0414
    [Header("QUICK DEBUG")]
    [SerializeField] private bool enableDebugInfo = true;
    [ShowIf("enableDebugInfo")] public float cooldownTimer;
    [ShowIf("enableDebugInfo")] public Vector2 aimDirection;
    [ShowIf("enableDebugInfo")] public Vector2 hitPoint;
    #pragma warning restore CS0414

    private Transform player;

    void Awake() => player = transform;

    void Update(){
        if(!IsPickaxeActive()) return;

        cooldownTimer -= Time.deltaTime;
        if(cooldownTimer > 0f) return;

        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen) return;

        Vector3 dir = GetAimDirection();
        aimDirection = new Vector2(dir.x, dir.z);

        if(Mouse.current.leftButton.isPressed)
            TryMine(dir);
    }

    bool IsPickaxeActive(){
        if(InventoryUI.Instance == null) return false;
        ItemData tool = InventoryUI.Instance.GetActiveToolItem();
        return tool != null && tool.toolType == ToolType.Pickaxe;
    }

    Vector3 GetAimDirection(){
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
        if(groundPlane.Raycast(ray, out float dist)){
            Vector3 worldPoint = ray.GetPoint(dist);
            Vector3 dir = worldPoint - transform.position;
            dir.y = 0f;
            return dir.normalized;
        }
        return Vector3.forward;
    }

    void TryMine(Vector3 dir){
        Vector3 center = transform.position + dir * miningRange;
        hitPoint = new Vector2(center.x, center.z);

        Collider[] hits = Physics.OverlapSphere(center, miningRadius);

        foreach(Collider hit in hits){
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

        Vector3 dir = aimDirection != Vector2.zero
            ? new Vector3(aimDirection.x, 0f, aimDirection.y)
            : Vector3.forward;
        Vector3 center = transform.position + dir * miningRange;

        Gizmos.color = new Color(1f, 0.6f, 0f, 0.6f);
        Gizmos.DrawWireSphere(center, miningRadius);
    }
}