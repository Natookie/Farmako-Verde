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

    [Header("VISUAL")]
    [SerializeField] private GameObject hitVfxPrefab;

    #pragma warning disable CS0414
    [Header("QUICK DEBUG")]
    [SerializeField] private bool enableDebugInfo = true;
    [ShowIf("enableDebugInfo")] public float cooldownTimer;
    [ShowIf("enableDebugInfo")] public Vector2 aimDirection;
    [ShowIf("enableDebugInfo")] public Vector2 hitPoint;
    [ShowIf("enableDebugInfo")] public bool lastHit;
    #pragma warning restore CS0414

    private Transform player;
    private PlayerLogic playerLogic;

    void Awake(){
        player = transform;
        playerLogic = GetComponentInParent<PlayerLogic>();
    }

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
        bool cursorLocked = playerLogic != null && playerLogic.IsTpsMode();
        if(cursorLocked) return GetAimCameraForward();
        return GetAimCursor();
    }

    Vector3 GetAimCursor(){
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

    Vector3 GetAimCameraForward(){
        Transform cam = Camera.main.transform;
        Vector3 fwd = cam.forward;
        fwd.y = 0f;

        if(fwd.sqrMagnitude < 0.0001f){
            Vector3 flat = transform.position - cam.position;
            flat.y = 0f;
            if(flat.sqrMagnitude < 0.0001f) return Vector3.forward;
            fwd = flat;
        }

        return fwd.normalized;
    }

    void TryMine(Vector3 dir){
        Vector3 center = transform.position + dir * miningRange;
        hitPoint = new Vector2(center.x, center.z);

        Collider[] hits = Physics.OverlapSphere(center, miningRadius);

        bool didHit = false;
        foreach(Collider hit in hits){
            if(hit.gameObject == gameObject) continue;

            IMineable target = hit.GetComponent<IMineable>();
            if(target != null){
                target.TakeDamage(miningDamage);
                didHit = true;
                break;
            }
        }

        lastHit = didHit;

        SpawnHitVfx(center, dir, didHit);

        cooldownTimer = miningCooldown;
    }

    void SpawnHitVfx(Vector3 position, Vector3 dir, bool didHit){
        if(hitVfxPrefab == null) return;
        if(UniversalPool.Instance == null) return;

        Quaternion rot = dir.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(dir, Vector3.up)
            : Quaternion.identity;

        MiningVfxController vfx = UniversalPool.Instance.Get<MiningVfxController>(hitVfxPrefab, position, rot);
        if(vfx == null) return;

        vfx.Play(dir, didHit);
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