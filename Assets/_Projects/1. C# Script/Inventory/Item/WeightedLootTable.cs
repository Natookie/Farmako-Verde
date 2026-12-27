using UnityEngine;
using System.Collections.Generic;
using NaughtyAttributes;

[CreateAssetMenu(fileName = "Weighted Loot Table", menuName = "Inventory/Weighted Loot Table")]
public class WeightedLootTable : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public ItemData item;
        [Min(1)] public int weight = 1;
        public int minAmount = 1;
        public int maxAmount = 1;
    }

    [Header("POOL")]
    public List<Entry> entries = new List<Entry>();

    [Header("CURRENCY")]
    public int minCurrency = 0;
    public int maxCurrency = 0;

    public ItemData Roll(){
        Entry picked = PickEntry();
        if(picked == null || picked.item == null) return null;
        return picked.item;
    }

    public Entry RollEntry() => PickEntry();
    public void RollAndCollect(){
        Entry picked = PickEntry();
        if(picked != null && picked.item != null){
            int amount = Random.Range(picked.minAmount, picked.maxAmount + 1);
            if(amount > 0) InventoryManager.Instance.AddItem(picked.item.itemName, amount);
            Debug.Log(picked.item.itemName);
        }

        RollCurrency();
    }

    public void RollAndSpawn(Vector3 worldPosition){
        Entry picked = PickEntry();
        if(picked != null && picked.item != null){
            int amount = Random.Range(picked.minAmount, picked.maxAmount + 1);
            if(amount > 0) SpawnPickup(picked.item, amount, worldPosition);
        }

        RollCurrency();
    }

    Entry PickEntry(){
        if(entries == null || entries.Count == 0) return null;

        int total = 0;
        foreach(var e in entries) total += e.weight;
        if(total <= 0) return null;

        int roll = Random.Range(0, total);
        int cum = 0;
        foreach(var e in entries){
            cum += e.weight;
            if(roll < cum) return e;
        }
        return entries[entries.Count - 1];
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

        Vector2 offset = Random.insideUnitCircle * 0.6f;
        Vector3 spawnPos = origin + new Vector3(offset.x, 0.5f, offset.y);

        GameObject obj = Instantiate(prefab, spawnPos, Quaternion.identity);
        ItemPickup comp = obj.GetComponent<ItemPickup>();
        if(comp != null) comp.Setup(item, amount);
    }
}