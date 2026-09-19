using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public class ItemPickup : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private float bobHeight = 0.15f;
    [SerializeField] private float bobSpeed = 3f;
    [SerializeField] private float pickupDelay = 0.5f;
    [SerializeField] private float lifetime = 60f;

    private ItemData itemData;
    private int amount = 1;
    private SpriteRenderer spriteRenderer;
    private Vector3 startPos;
    private float bobTimer;
    private float spawnTime;

    void Awake(){
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        CircleCollider2D col = GetComponent<CircleCollider2D>();
        col.isTrigger = true;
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
        bobTimer += Time.deltaTime * bobSpeed;
        float yOffset = Mathf.Sin(bobTimer) * bobHeight;
        transform.position = startPos + new Vector3(0f, yOffset, 0f);
    }

    void OnTriggerEnter2D(Collider2D other){
        if(!other.CompareTag("Player")) return;
        if(Time.time - spawnTime < pickupDelay) return;

        if(itemData != null && InventoryManager.Instance != null)
            InventoryManager.Instance.AddItem(itemData.itemName, amount);

        Destroy(gameObject);
    }
}