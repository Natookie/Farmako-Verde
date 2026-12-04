using UnityEngine;

public class MineralNode : MonoBehaviour, IMineable
{
    [SerializeField] private SpriteRenderer spriteRenderer;

    private MineralData mineralData;
    private float currentHealth;

    void Awake(){
        spriteRenderer ??= GetComponent<SpriteRenderer>();
    }

    public void Setup(MineralData data){
        mineralData = data;
        currentHealth = data.maxHealth;

        if(spriteRenderer != null && data.worldSprite != null)
            spriteRenderer.sprite = data.worldSprite;
    }

    public void TakeDamage(float amount){
        currentHealth -= amount;
        if(currentHealth <= 0f) Mine();
    }

    public void Mine(){
        if(mineralData != null && mineralData.lootTable != null)
            mineralData.lootTable.RollAndSpawn(transform.position);

        if(CaveRunStats.Instance != null)
            CaveRunStats.Instance.AddMineral();

        Destroy(gameObject);
    }
}