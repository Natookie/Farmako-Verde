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

        if(spriteRenderer != null){
            Sprite sprite = data.worldSprite;
            spriteRenderer.sprite = sprite;
        }
    }

    public void TakeDamage(float amount){
        Debug.Log("siakoi");
        currentHealth -= amount;
        if(currentHealth <= 0f) Mine();
    }

    public void Mine(){
        if(mineralData != null && mineralData.lootTable != null)
            mineralData.lootTable.RollAndSpawn(transform.position);

        Destroy(gameObject);
    }
}