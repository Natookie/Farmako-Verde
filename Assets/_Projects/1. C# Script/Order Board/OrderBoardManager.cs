using UnityEngine;
using System;
using System.Collections.Generic;
using NaughtyAttributes;

public class OrderBoardManager : MonoBehaviour
{
    public static OrderBoardManager Instance { get; private set; }

    [Header("REFERENCES")]
    [SerializeField] private ItemDatabase itemDatabase;
    [SerializeField] private CustomerDatabase customerDatabase;

    [Header("ORDER SETTINGS")]
    [SerializeField] private ItemCategory orderCategory = ItemCategory.Potions;

    [Header("DESCRIPTION POOL")]
    [SerializeField] private string[] descriptionTemplates = new string[]{
        "I would like to have {item}, please.",
        "Could you get me {item}?",
        "I'm looking for {item}.",
        "Do you happen to have {item}?",
        "One {item}, if you don't mind.",
        "I need {item} for something important.",
    };

    [Header("SLOT SETTINGS")]
    [SerializeField] private int maxSlots = 8;
    [SerializeField] private int currentSlots = 5;
    [SerializeField] private int upgradeLevel;

    [Header("ORDER SPAWNING")]
    [SerializeField] private float[] spawnIntervalMinutes = new float[] { 3f, 5f, 10f };
    [SerializeField] private float minSpawnChance = 10f;
    [SerializeField] private float maxSpawnChance = 100f;

    [Header("QUICK DEBUG")]
    [SerializeField] private bool showDebug;
    [ReadOnly] public int orderCount;

    public event Action OnOrdersChanged;

    public struct OrderSlotData{
        public bool isFilled;
        public long nextSpawnUnix;
        public string orderName;
        public int orderPrice;
        public string customerName;
        public string orderDescription;
    }

    private bool[] occupied = new bool[0];
    private long[] nextSpawnUnix = new long[0];
    private OrderSlotData[] slotData = new OrderSlotData[0];

    private string lastCustomerName;

    [Button("Reset Value", EButtonEnableMode.Always)]
    public void ResetValue(){
        orderCategory = ItemCategory.Potions;
        currentSlots = 5;
        upgradeLevel = 0;
        minSpawnChance = 10f;
        maxSpawnChance = 100f;
    }

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        if(maxSlots < currentSlots) maxSlots = currentSlots;
        if(maxSlots < 1) maxSlots = 1;

        occupied = new bool[maxSlots];
        nextSpawnUnix = new long[maxSlots];
        slotData = new OrderSlotData[maxSlots];

        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        for(int i = 0; i < maxSlots; i++){
            slotData[i] = new OrderSlotData{ isFilled = false, nextSpawnUnix = 0 };
            if(i >= currentSlots) continue;
            nextSpawnUnix[i] = now + GetRandomIntervalSeconds();
            slotData[i].nextSpawnUnix = nextSpawnUnix[i];
        }
    }

    void Update(){
        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        bool changed = false;

        for(int i = 0; i < currentSlots; i++){
            if(occupied[i]) continue;
            if(now < nextSpawnUnix[i]) continue;

            if(TrySpawnAt(i)) changed = true;
        }

        if(changed) OnOrdersChanged?.Invoke();
    }

    #region SPAWNING
    long GetRandomIntervalSeconds(){
        if(spawnIntervalMinutes == null || spawnIntervalMinutes.Length == 0) return 300;

        float minutes = spawnIntervalMinutes[UnityEngine.Random.Range(0, spawnIntervalMinutes.Length)];
        return (long)(minutes * 60f);
    }

    bool TrySpawnAt(int slot){
        if(slot < 0 || slot >= currentSlots) return false;
        if(occupied[slot]) return false;

        float emptyRatio = 1f - ((float)orderCount / currentSlots);
        float spawnChance = Mathf.Lerp(minSpawnChance, maxSpawnChance, emptyRatio);
        float roll = UnityEngine.Random.Range(0f, 100f);

        if(showDebug) Debug.Log($"Slot {slot} spawn roll: {roll:F1}% / {spawnChance:F1}% (empty ratio: {emptyRatio * 100:F0}%)");

        if(roll <= spawnChance){
            FillSlot(slot);
            return true;
        }

        nextSpawnUnix[slot] = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + GetRandomIntervalSeconds();
        slotData[slot].nextSpawnUnix = nextSpawnUnix[slot];
        return true;
    }

    void FillSlot(int slot){
        if(slot < 0 || slot >= currentSlots) return;
        if(itemDatabase == null){
            Debug.LogWarning("Item database is not assigned!");
            return;
        }
        if(customerDatabase == null){
            Debug.LogWarning("Customer database is not assigned!");
            return;
        }

        List<ItemData> availableItems = itemDatabase.GetItemsByCategory(orderCategory);
        if(availableItems == null || availableItems.Count == 0){
            Debug.LogWarning($"No items found in category: {orderCategory}");
            return;
        }

        ItemData randomItem = availableItems[UnityEngine.Random.Range(0, availableItems.Count)];
        string customerName = PickCustomerName();
        int price = itemDatabase.GetItemSellPrice(randomItem);
        string description = BuildDescription(randomItem.itemName);

        occupied[slot] = true;
        nextSpawnUnix[slot] = 0;

        slotData[slot] = new OrderSlotData{
            isFilled = true,
            nextSpawnUnix = 0,
            orderName = randomItem.itemName,
            orderPrice = price,
            customerName = customerName,
            orderDescription = description
        };

        RecountOrders();

        if(showDebug) Debug.Log($"Order created in slot {slot}: {randomItem.itemName} for {customerName} (${price})");
    }

    string PickCustomerName(){
        if(customerDatabase == null) return "Customer";

        string name = customerDatabase.GetRandomName();
        if(customerDatabase.Count > 1 && name == lastCustomerName)
            name = customerDatabase.GetRandomName();

        lastCustomerName = name;
        return name;
    }

    string BuildDescription(string item){
        if(descriptionTemplates == null || descriptionTemplates.Length == 0) return "";

        string template = descriptionTemplates[UnityEngine.Random.Range(0, descriptionTemplates.Length)];
        if(string.IsNullOrEmpty(template)) return "";
        if(string.IsNullOrEmpty(item)) return template;

        return template.Replace("{item}", item);
    }
    #endregion

    #region COMPLETE / DISCARD
    public void CompleteOrder(int slot){
        if(slot < 0 || slot >= currentSlots) return;
        if(!occupied[slot]) return;

        int price = slotData[slot].orderPrice;

        if(GameManager.Instance != null)
            GameManager.Instance.AddBicol(price);

        occupied[slot] = false;
        nextSpawnUnix[slot] = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + GetRandomIntervalSeconds();

        slotData[slot] = new OrderSlotData{
            isFilled = false,
            nextSpawnUnix = nextSpawnUnix[slot]
        };

        RecountOrders();

        if(showDebug) Debug.Log($"Order completed in slot {slot}! +${price}");

        OnOrdersChanged?.Invoke();
    }

    public void DiscardOrder(int slot){
        if(slot < 0 || slot >= currentSlots) return;
        if(!occupied[slot]) return;

        occupied[slot] = false;
        nextSpawnUnix[slot] = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + GetRandomIntervalSeconds();

        slotData[slot] = new OrderSlotData{
            isFilled = false,
            nextSpawnUnix = nextSpawnUnix[slot]
        };

        RecountOrders();

        if(showDebug) Debug.Log($"Order discarded in slot {slot} (no penalty)");

        OnOrdersChanged?.Invoke();
    }

    public void CompleteAllOrders(){
        for(int i = 0; i < currentSlots; i++){
            if(occupied[i]) CompleteOrder(i);
        }
    }
    #endregion

    #region UPGRADE
    public void UpgradeSlots(){
        if(upgradeLevel >= 2){
            if(showDebug) Debug.Log("Max upgrade level reached!");
            return;
        }

        upgradeLevel++;
        int newSlots = SlotsForLevel(upgradeLevel);
        if(newSlots > maxSlots) newSlots = maxSlots;

        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        for(int i = currentSlots; i < newSlots; i++){
            if(i < nextSpawnUnix.Length && nextSpawnUnix[i] <= now){
                nextSpawnUnix[i] = now + GetRandomIntervalSeconds();
                slotData[i].nextSpawnUnix = nextSpawnUnix[i];
            }
        }

        currentSlots = newSlots;

        if(showDebug) Debug.Log($"Order board upgraded! Slots: {currentSlots} (Level {upgradeLevel})");

        OnOrdersChanged?.Invoke();
    }

    int SlotsForLevel(int level){
        return level switch{
            0 => 5,
            1 => 6,
            2 => 8,
            _ => 5
        };
    }
    #endregion

    #region QUERIES
    public OrderSlotData GetSlotData(int index){
        if(index < 0 || index >= slotData.Length) return default;
        return slotData[index];
    }

    public int UpgradeLevel => upgradeLevel;
    public int CurrentSlots => currentSlots;
    public int MaxSlots => maxSlots;
    public ItemDatabase ItemDatabase => itemDatabase;
    #endregion

    #region SAVE / LOAD
    public List<OrderSlotSave> GetSlotsForSave(){
        List<OrderSlotSave> list = new List<OrderSlotSave>();

        for(int i = 0; i < maxSlots; i++){
            OrderSlotSave data = new OrderSlotSave{
                slotIndex = i,
                isFilled = occupied[i],
                nextSpawnUnix = nextSpawnUnix[i]
            };

            if(occupied[i]){
                data.orderName = slotData[i].orderName;
                data.orderPrice = slotData[i].orderPrice;
                data.customerName = slotData[i].customerName;
                data.orderDescription = slotData[i].orderDescription;
            }

            list.Add(data);
        }

        return list;
    }

    public void LoadFromSave(int level, List<OrderSlotSave> saveSlots){
        upgradeLevel = Mathf.Clamp(level, 0, 2);
        currentSlots = SlotsForLevel(upgradeLevel);
        if(currentSlots > maxSlots) currentSlots = maxSlots;

        for(int i = 0; i < occupied.Length; i++){
            occupied[i] = false;
            nextSpawnUnix[i] = 0;
            slotData[i] = new OrderSlotData{ isFilled = false, nextSpawnUnix = 0 };
        }

        long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if(saveSlots != null){
            foreach(OrderSlotSave entry in saveSlots){
                if(entry == null) continue;
                if(entry.slotIndex < 0 || entry.slotIndex >= currentSlots) continue;
                if(entry.slotIndex >= maxSlots) continue;

                if(entry.isFilled){
                    occupied[entry.slotIndex] = true;
                    nextSpawnUnix[entry.slotIndex] = 0;

                    slotData[entry.slotIndex] = new OrderSlotData{
                        isFilled = true,
                        nextSpawnUnix = 0,
                        orderName = entry.orderName,
                        orderPrice = entry.orderPrice,
                        customerName = entry.customerName,
                        orderDescription = entry.orderDescription
                    };
                }
                else{
                    long next = entry.nextSpawnUnix;
                    if(next <= now) next = now + GetRandomIntervalSeconds();

                    nextSpawnUnix[entry.slotIndex] = next;
                    slotData[entry.slotIndex] = new OrderSlotData{
                        isFilled = false,
                        nextSpawnUnix = next
                    };
                }
            }
        }

        for(int i = 0; i < currentSlots; i++){
            if(occupied[i]) continue;
            if(nextSpawnUnix[i] > 0) continue;

            nextSpawnUnix[i] = now + GetRandomIntervalSeconds();
            slotData[i].nextSpawnUnix = nextSpawnUnix[i];
        }

        RecountOrders();

        OnOrdersChanged?.Invoke();
    }
    #endregion

    void RecountOrders(){
        int count = 0;
        for(int i = 0; i < occupied.Length; i++) if(occupied[i]) count++;
        orderCount = count;
    }

    void OnDestroy(){
        if(Instance == this) Instance = null;
    }
}