using UnityEngine;

public class MineralNode : MonoBehaviour
{
    [Header("STATS")]
    [SerializeField] private float maxHealth = 10f;
    private float currentHealth;
    private ItemData itemData;
    private SpriteRenderer spriteRenderer;

    [Header("LOOT")]
    [SerializeField] private LootTable lootTable;

    void Awake(){
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Setup(ItemData data){
        itemData = data;
        currentHealth = maxHealth;
        if(spriteRenderer != null && data.itemIcon != null) spriteRenderer.sprite = data.itemIcon;
    }

    public void TakeDamage(float amount){
        currentHealth -= amount;
        if(currentHealth <= 0f) Mine();
    }

    public void Mine(){
        Destroy(gameObject);
    }
}