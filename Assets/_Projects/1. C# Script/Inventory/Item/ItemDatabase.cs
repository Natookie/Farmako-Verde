using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Item Database", menuName = "Inventory/Item Database")]
public class ItemDatabase : ScriptableObject
{
    [Header("ITEM DATABASE")]
    [SerializeField] private List<ItemData> items = new List<ItemData>();
    private Dictionary<string, ItemData> itemDictionary;
    private Dictionary<string, CropData> cropDictionary;
    
    public List<ItemData> Items => items;

    public ItemData GetItem(string itemName){
        BuildDictionary();
        return itemDictionary.TryGetValue(itemName, out ItemData item) ? item : null;
    }

    public void SetItems(List<ItemData> newItems){
        items = newItems;
        itemDictionary = null;
        cropDictionary = null;
    }

    public List<ItemData> GetItemsByCategory(ItemCategory category){
        if(category == ItemCategory.All) return new List<ItemData>(items);
        return items.FindAll(item => item.category == category);
    }

    void BuildDictionary(){
        if(itemDictionary != null && itemDictionary.Count == items.Count) return;
        itemDictionary = new Dictionary<string, ItemData>();
        foreach(ItemData item in items)
            if(item != null && !string.IsNullOrEmpty(item.itemName)) itemDictionary[item.itemName] = item;
    }

    public CropData GetCrop(string cropName){
        BuildCropDictionary();
        if(string.IsNullOrEmpty(cropName)) return null;
        return cropDictionary.TryGetValue(cropName, out CropData crop) ? crop : null;
    }

    void BuildCropDictionary(){
        if(cropDictionary != null) return;
        cropDictionary = new Dictionary<string, CropData>();
        foreach(ItemData item in items){
            if(item == null || item.cropData == null) continue;
            string key = item.cropData.cropName;
            if(string.IsNullOrEmpty(key)) continue;
            cropDictionary[key] = item.cropData;
        }
    }
}