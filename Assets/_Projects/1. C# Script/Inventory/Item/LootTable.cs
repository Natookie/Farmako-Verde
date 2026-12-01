using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Loot Table", menuName = "Inventory/Loot Table")]
public class LootTable : ScriptableObject
{
    [System.Serializable]
    public class LootDrop
    {
        public ItemData item;
        [Range(0f, 1f)] public float dropChance = 1f;
        public int minAmount = 1;
        public int maxAmount = 1;
    }

    [Header("DROPS")]
    public List<LootDrop> drops = new List<LootDrop>();

    [Header("CURRENCY")]
    public int minCurrency = 0;
    public int maxCurrency = 0;

    [Header("DROP PHYSICS")]
    [SerializeField] private float scatterRadius = 0.6f;
    [SerializeField] private float spawnHeight = 0.5f;

    public void RollAndSpawn(Vector3 worldPosition){
        List<(ItemData item, int amount)> rolled = RollDrops();
        foreach(var (item, amount) in rolled)
            SpawnPickup(item, amount, worldPosition);

        RollCurrency();
    }

    public void RollAndCollect(){
        List<(ItemData item, int amount)> rolled = RollDrops();
        foreach(var (item, amount) in rolled)
            InventoryManager.Instance.AddItem(item.itemName, amount);

        RollCurrency();
    }

    List<(ItemData item, int amount)> RollDrops(){
        List<(ItemData, int)> result = new List<(ItemData, int)>();

        foreach(LootDrop drop in drops){
            if(drop.item == null) continue;
            if(Random.value > drop.dropChance) continue;

            int amount = Random.Range(drop.minAmount, drop.maxAmount + 1);
            if(amount <= 0) continue;

            result.Add((drop.item, amount));
        }

        return result;
    }

    void RollCurrency(){
        if(minCurrency <= 0 && maxCurrency <= 0) return;

        int currency = Random.Range(minCurrency, maxCurrency + 1);
        if(currency > 0) GameManager.Instance.AddBicol(currency);
    }

    void SpawnPickup(ItemData item, int amount, Vector3 origin){
        GameObject prefab = GameAssets.Instance != null ? GameAssets.Instance.pickupPrefab : null;

        if(prefab == null){
            InventoryManager.Instance.AddItem(item.itemName, amount);
            return;
        }

        Vector2 offset = Random.insideUnitCircle * scatterRadius;
        Vector3 spawnPos = origin + new Vector3(offset.x, spawnHeight, offset.y);

        GameObject obj = Instantiate(prefab, spawnPos, Quaternion.identity);
        ItemPickup comp = obj.GetComponent<ItemPickup>();
        if(comp != null) comp.Setup(item, amount);
    }
}