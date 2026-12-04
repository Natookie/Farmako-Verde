using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class ItemPickup : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private float pickupDelay = 0.5f;
    [SerializeField] private float lifetime = 60f;

    [Header("COLLECT")]
    [SerializeField] private float pickupHeight = 0.8f;
    [SerializeField] private float collectAccel = 30f;
    [SerializeField] private float collectStartSpeed = 2f;
    [SerializeField] private float collectSnapDistance = 0.15f;
    [SerializeField] private float collectShrinkDuration = 0.15f;

    private enum State { Bobbing, Collecting }

    private ItemData itemData;
    private int amount = 1;
    private SpriteRenderer spriteRenderer;
    private Vector3 startPos;
    private float bobTimer;
    private float spawnTime;

    private State state = State.Bobbing;
    private Transform collectTarget;
    private float collectSpeed;
    private float collectTimer;
    private Vector3 collectBaseScale;

    void Awake(){
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        SphereCollider col = GetComponent<SphereCollider>();
        col.isTrigger = true;
        collectBaseScale = transform.localScale;
    }

    public void Setup(ItemData item, int quantity){
        itemData = item;
        amount = quantity;
        startPos = transform.position;
        spawnTime = Time.time;

        if(spriteRenderer != null && item != null)
            spriteRenderer.sprite = item.itemIcon;

        Destroy(gameObject, lifetime);
    }

    void Update(){
        if(state == State.Bobbing){
            bobTimer += Time.deltaTime * bobSpeed;
            float yOffset = Mathf.Sin(bobTimer) * bobHeight;
            transform.position = startPos + new Vector3(0f, yOffset, 0f);
            return;
        }

        UpdateCollecting();
    }

    void UpdateCollecting(){
        if(collectTarget == null){
            FinishCollect();
            return;
        }

        collectSpeed += collectAccel * Time.deltaTime;
        collectTimer += Time.deltaTime;

        Vector3 target = collectTarget.position + Vector3.up * pickupHeight;
        Vector3 toTarget = target - transform.position;
        float distance = toTarget.magnitude;

        if(distance <= collectSnapDistance){
            FinishCollect();
            return;
        }

        Vector3 step = toTarget.normalized * Mathf.Min(collectSpeed * Time.deltaTime, distance);
        transform.position += step;

        if(collectShrinkDuration > 0f){
            float t = Mathf.Clamp01(collectTimer / collectShrinkDuration);
            transform.localScale = Vector3.Lerp(collectBaseScale, Vector3.zero, t);
        }
    }

    void FinishCollect(){
        if(itemData == null) return;

        if(RegionManager.Instance != null && RegionManager.Instance.RegionIsActive("cave")){
            if(CaveRunStats.Instance != null)
                CaveRunStats.Instance.AddLoot(itemData.itemName, amount);
        }
        else if(InventoryManager.Instance != null){
            InventoryManager.Instance.AddItem(itemData.itemName, amount);
        }

        Destroy(gameObject);
    }

    void OnTriggerEnter(Collider other){
        if(state != State.Bobbing) return;
        if(!other.CompareTag("Player")) return;
        if(Time.time - spawnTime < pickupDelay) return;

        collectTarget = other.transform;
        collectSpeed = collectStartSpeed;
        collectTimer = 0f;
        state = State.Collecting;
    }
}