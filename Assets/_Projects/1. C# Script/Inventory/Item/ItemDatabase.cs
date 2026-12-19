using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Item Database", menuName = "Inventory/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [Header("ITEM DATABASE")]
    [SerializeField] private List<ItemData> items = new List<ItemData>();
    [SerializeField] private ItemTierTable tierTable;

    private Dictionary<string, ItemData> itemDictionary;

    public List<ItemData> Items => items;
    public ItemTierTable TierTable => tierTable;

    public void SetItems(List<ItemData> newItems){
        items = newItems;
        itemDictionary = null;
    }

    public ItemData GetItem(string itemName){
        BuildDictionary();
        return itemDictionary.TryGetValue(itemName, out ItemData item) ? item : null;
    }

    public List<ItemData> GetItemsByCategory(ItemCategory category){
        if(category == ItemCategory.All) return new List<ItemData>(items);
        return items.FindAll(item => item.category == category);
    }

    public List<ItemData> GetItemsByCategoryAndTier(ItemCategory category, ItemTier tier){
        List<ItemData> result = new List<ItemData>();

        for(int i = 0; i < items.Count; i++){
            ItemData item = items[i];
            if(item == null) continue;
            if(category != ItemCategory.All && item.category != category) continue;
            if(item.tier != tier) continue;
            result.Add(item);
        }

        return result;
    }

    public List<ItemData> GetItemsByTier(ItemTier tier){
        return GetItemsByCategoryAndTier(ItemCategory.All, tier);
    }

    public int GetItemSellPrice(ItemData item){
        if(item == null) return 0;
        return item.GetSellPrice(tierTable);
    }

    void BuildDictionary(){
        if(itemDictionary != null && itemDictionary.Count == items.Count) return;
        itemDictionary = new Dictionary<string, ItemData>();
        foreach(ItemData item in items)
            if(item != null && !string.IsNullOrEmpty(item.itemName)) itemDictionary[item.itemName] = item;
    }
}