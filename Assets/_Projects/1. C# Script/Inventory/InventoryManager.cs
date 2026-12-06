using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using NaughtyAttributes;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [Header("REFERENCES")]
    [SerializeField] private ItemDatabase itemDatabase;
    [SerializeField] private InventoryUI inventoryUI;

    [Header("INVENTORY")]
    [SerializeField] private List<InventorySaveData> inventoryItems = new List<InventorySaveData>();

    [Header("STARTER ITEMS")]
    [SerializeField] private ItemData[] starterItems;

    [Header("QUICK DEBUG")]
    [ReadOnly] public int totalSlots;
    [ReadOnly] public int usedSlots;
    [SerializeField] private bool enableDebugTool = true;
    [ShowIf("enableDebugTool")][SerializeField] private ItemData itemToAdd;
    [ShowIf("enableDebugTool")][SerializeField] private int itemQuantityToAdd;

    public event System.Action OnInventoryChanged;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    IEnumerator Start(){
        yield return new WaitForEndOfFrame();
        SeedStarterItems();
    }

    void SeedStarterItems(){
        if(starterItems == null) return;
        foreach(ItemData item in starterItems){
            if(item == null) continue;
            if(GetItemQuantity(item.itemName) > 0) continue;
            AddItem(item.itemName, 1);
        }
    }

    #region ADD/REMOVE ITEMS
    public void AddItem(string itemName, int quantity = 1){
        ItemData item = itemDatabase.GetItem(itemName);
        if(item == null){
            Debug.LogWarning($"Item '{itemName}' not found in database!");
            return;
        }

        InventorySaveData existing = inventoryItems.Find(i => i.itemName == itemName);

        if(existing != null && item.isStackable) existing.quantity = Mathf.Min(existing.quantity + quantity, item.maxStackSize);
        else{
            inventoryItems.Add(new InventorySaveData{
                itemName = itemName,
                quantity = item.isStackable ? Mathf.Min(quantity, item.maxStackSize) : 1
            });
        }

        UpdateSlotCount();
        OnInventoryChanged?.Invoke();
    }

    public void RemoveItem(string itemName, int quantity = 1){
        InventorySaveData existing = inventoryItems.Find(i => i.itemName == itemName);
        if(existing == null) return;

        existing.quantity -= quantity;
        if(existing.quantity <= 0) inventoryItems.Remove(existing);

        UpdateSlotCount();
        OnInventoryChanged?.Invoke();
    }
    #endregion

    #region  DEBUG
    [Button("Add Item (Debug)", EButtonEnableMode.Playmode)]
    public void DebugAddItem(){
        if(!enableDebugTool) return;
        if(itemToAdd == null) return;
        AddItem(itemToAdd.itemName, itemQuantityToAdd);
    }
    [Button("Remove Item (Debug)", EButtonEnableMode.Playmode)]
    public void DebugRemoveItem(){
        if(!enableDebugTool) return;
        if(itemToAdd == null) return;
        RemoveItem(itemToAdd.itemName, itemQuantityToAdd);
    }

    [Button("Add All Items (Debug)", EButtonEnableMode.Playmode)]
    public void DebugAddAllItemsButton() => DebugAddAllItems(5);
    public void DebugAddAllItems(int quantity = 5){
        if(!enableDebugTool) return;
        if(itemDatabase == null){
            Debug.LogWarning("InventoryManager: itemDatabase is not assigned.");
            return;
        }

        List<ItemData> allItems = itemDatabase.GetItemsByCategory(ItemCategory.All);
        if(allItems == null || allItems.Count == 0){
            Debug.LogWarning("InventoryManager: item database is empty.");
            return;
        }

        int added = 0;
        int skipped = 0;

        foreach(ItemData item in allItems){
            if(item == null) continue;

            if(item.category == ItemCategory.Tools || item.category == ItemCategory.Special){
                skipped++;
                continue;
            }

            AddItem(item.itemName, quantity);
            added++;
        }

        Debug.Log($"DebugAddAllItems: added {quantity}x of {added} items, skipped {skipped} (Tools/Special).");
    }
    #endregion

    #region SWAP
    public bool SwapItems(string nameA, string nameB){
        if(string.IsNullOrEmpty(nameA) || string.IsNullOrEmpty(nameB)) return false;
        if(nameA == nameB) return false;

        int indexA = inventoryItems.FindIndex(i => i.itemName == nameA);
        int indexB = inventoryItems.FindIndex(i => i.itemName == nameB);
        if(indexA < 0 || indexB < 0) return false;

        InventorySaveData temp = inventoryItems[indexA];
        inventoryItems[indexA] = inventoryItems[indexB];
        inventoryItems[indexB] = temp;

        OnInventoryChanged?.Invoke();
        return true;
    }
    #endregion

    #region QUERRIES
    public int GetItemQuantity(string itemName){
        InventorySaveData existing = inventoryItems.Find(i => i.itemName == itemName);
        return existing != null ? existing.quantity : 0;
    }

    public List<InventorySaveData> GetItemsByCategory(ItemCategory category){
        if(category == ItemCategory.All) return new List<InventorySaveData>(inventoryItems);

        return inventoryItems.FindAll(slot => {
            ItemData item = itemDatabase.GetItem(slot.itemName);
            return item != null && item.category == category;
        });
    }

    public bool HasItem(string itemName, int quantity = 1) => GetItemQuantity(itemName) >= quantity;
    public ItemData GetItemData(string itemName) => itemDatabase.GetItem(itemName);
    #endregion

    #region SAVE/LOAD
    public List<InventorySaveData> GetInventoryForSave(){
        return new List<InventorySaveData>(inventoryItems);
    }

    public void LoadFromSave(List<InventorySaveData> savedItems){
        inventoryItems.Clear();
        if(savedItems != null) inventoryItems = new List<InventorySaveData>(savedItems);
        UpdateSlotCount();
    }

    void UpdateSlotCount(){
        usedSlots = inventoryItems.Count;
        if(inventoryUI != null) inventoryUI.UpdateUI();
    }
    #endregion
}