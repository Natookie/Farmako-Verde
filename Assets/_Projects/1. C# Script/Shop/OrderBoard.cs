using UnityEngine;
using NaughtyAttributes;
using System.Collections.Generic;

public class OrderBoard : MonoBehaviour, IInteractable
{
    public static OrderBoard Instance {get; private set;}

    [SerializeField] private string prompt = "Interact Here";

    [Header("REFERENCES")]
    [SerializeField] private ItemDatabase itemDatabase;
    [SerializeField] private CustomerDatabase customerDatabase;
    [SerializeField] private Transform orderParent;
    [SerializeField] private GameObject orderListPrefab;

    [Header("ORDER SETTINGS")]
    [SerializeField] private ItemCategory orderCategory = ItemCategory.Potions;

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
    [ReadOnly] public bool isSpawnRollActive;
    [ReadOnly] public int currentSpawnRoll;

    private readonly List<OrderList> slots = new List<OrderList>();
    private bool[] occupied = new bool[0];
    private long[] nextSpawnUnix = new long[0];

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

        BuildPool();

        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        for(int i = 0; i < maxSlots; i++){
            if(i >= currentSlots) continue;
            nextSpawnUnix[i] = now + GetRandomIntervalSeconds();
        }
    }

    void Update(){
        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        for(int i = 0; i < currentSlots; i++){
            if(occupied[i]) continue;
            if(now < nextSpawnUnix[i]) continue;

            TrySpawnAt(i);
        }
    }

    #region POOL
    void BuildPool(){
        if(orderParent == null){
            Debug.LogWarning("OrderBoard: orderParent is not assigned!");
            return;
        }

        if(orderListPrefab == null){
            Debug.LogWarning("OrderBoard: orderListPrefab is not assigned!");
            return;
        }

        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        for(int i = 0; i < maxSlots; i++){
            GameObject obj = Instantiate(orderListPrefab, orderParent);
            obj.name = $"OrderSlot_{i}";

            OrderList slot = obj.GetComponent<OrderList>();
            if(slot == null){
                Debug.LogWarning($"OrderBoard: slot prefab missing OrderList.");
                Destroy(obj);
                continue;
            }

            slot.SetBoard(this);
            slot.SetEmpty(now + GetRandomIntervalSeconds());
            slots.Add(slot);
        }

        RefreshSlotVisibility();
    }

    void RefreshSlotVisibility(){
        for(int i = 0; i < slots.Count; i++){
            if(slots[i] == null) continue;

            bool inPlay = i < currentSlots;
            slots[i].gameObject.SetActive(inPlay);
        }
    }
    #endregion

    #region SPAWNING
    long GetRandomIntervalSeconds(){
        if(spawnIntervalMinutes == null || spawnIntervalMinutes.Length == 0) return 300;

        float minutes = spawnIntervalMinutes[Random.Range(0, spawnIntervalMinutes.Length)];
        return (long)(minutes * 60f);
    }

    void TrySpawnAt(int slot){
        if(slot < 0 || slot >= currentSlots) return;
        if(occupied[slot]) return;

        float emptyRatio = 1f - ((float)orderCount / currentSlots);
        float spawnChance = Mathf.Lerp(minSpawnChance, maxSpawnChance, emptyRatio);
        float roll = Random.Range(0f, 100f);

        if(showDebug) Debug.Log($"Slot {slot} spawn roll: {roll:F1}% / {spawnChance:F1}% (empty ratio: {emptyRatio * 100:F0}%)");

        if(roll <= spawnChance){
            FillSlot(slot);
            return;
        }

        nextSpawnUnix[slot] = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + GetRandomIntervalSeconds();
        if(slots[slot] != null) slots[slot].SetEmpty(nextSpawnUnix[slot]);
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

        ItemData randomItem = availableItems[Random.Range(0, availableItems.Count)];
        string customerName = PickCustomerName();

        OrderList slotList = slots[slot];
        if(slotList == null) return;

        int price = itemDatabase.GetItemSellPrice(randomItem);

        occupied[slot] = true;
        slotList.SetFilled(customerName, randomItem.itemName, price, randomItem.itemIcon);
        slotList.SetOrderData(randomItem, this);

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
    #endregion

    #region HELPERS
    int FindSlotIndex(OrderList order){
        for(int i = 0; i < slots.Count; i++){
            if(slots[i] == order) return i;
        }
        return -1;
    }

    void RecountOrders(){
        int count = 0;
        for(int i = 0; i < occupied.Length; i++) if(occupied[i]) count++;
        orderCount = count;
    }

    int SlotsForLevel(int level){
        return level switch{
            0 => 5,
            1 => 6,
            2 => 8,
            _ => 5
        };
    }

    [Button("Force Create Order", EButtonEnableMode.Playmode)]
    public void CreateOrder(){
        for(int i = 0; i < currentSlots; i++){
            if(!occupied[i]){
                FillSlot(i);
                return;
            }
        }

        if(showDebug) Debug.Log("Board is full!");
    }
    #endregion

    #region COMPLETE / DISCARD
    public void CompleteOrder(OrderList order){
        if(order == null) return;

        int slot = FindSlotIndex(order);
        if(slot < 0){
            Debug.LogWarning("Order not found in active slots!");
            return;
        }

        if(!occupied[slot]) return;

        if(GameManager.Instance != null)
            GameManager.Instance.AddBicol(order.GetPrice());

        occupied[slot] = false;
        nextSpawnUnix[slot] = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + GetRandomIntervalSeconds();
        order.SetEmpty(nextSpawnUnix[slot]);

        RecountOrders();

        if(showDebug) Debug.Log($"Order completed in slot {slot}! +${order.GetPrice()}");
    }

    public void DiscardOrder(OrderList order){
        if(order == null) return;

        int slot = FindSlotIndex(order);
        if(slot < 0){
            Debug.LogWarning("Order not found in active slots!");
            return;
        }

        if(!occupied[slot]) return;

        occupied[slot] = false;
        nextSpawnUnix[slot] = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + GetRandomIntervalSeconds();
        order.SetEmpty(nextSpawnUnix[slot]);

        RecountOrders();

        if(showDebug) Debug.Log($"Order discarded in slot {slot} (no penalty)");
    }

    public void CompleteAllOrders(){
        List<OrderList> snapshot = GetActiveOrders();
        if(snapshot.Count == 0){
            if(showDebug) Debug.Log("No orders to complete!");
            return;
        }

        foreach(OrderList order in snapshot) CompleteOrder(order);

        if(showDebug) Debug.Log($"Completed all {snapshot.Count} orders!");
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

        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        for(int i = currentSlots; i < newSlots; i++){
            if(i < nextSpawnUnix.Length && nextSpawnUnix[i] <= now){
                nextSpawnUnix[i] = now + GetRandomIntervalSeconds();
                if(i < slots.Count && slots[i] != null) slots[i].SetEmpty(nextSpawnUnix[i]);
            }
        }

        currentSlots = newSlots;
        RefreshSlotVisibility();

        if(showDebug) Debug.Log($"Order board upgraded! Slots: {currentSlots} (Level {upgradeLevel})");
    }
    #endregion

    #region SAVE / LOAD
    public List<OrderSlotSave> GetSlotsForSave(){
        List<OrderSlotSave> list = new List<OrderSlotSave>();

        for(int i = 0; i < slots.Count; i++){
            OrderList slot = slots[i];
            if(slot == null) continue;

            OrderSlotSave data = new OrderSlotSave{
                slotIndex = i,
                isFilled = occupied[i],
                nextSpawnUnix = nextSpawnUnix[i]
            };

            if(occupied[i]){
                data.orderName = slot.OrderName;
                data.orderPrice = slot.GetPrice();
                data.customerName = slot.CustomerName;
                data.orderDescription = slot.OrderDescription;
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
        }

        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if(saveSlots != null){
            foreach(OrderSlotSave entry in saveSlots){
                if(entry == null) continue;
                if(entry.slotIndex < 0 || entry.slotIndex >= currentSlots) continue;
                if(entry.slotIndex >= slots.Count) continue;

                OrderList slot = slots[entry.slotIndex];
                if(slot == null) continue;

                if(entry.isFilled){
                    occupied[entry.slotIndex] = true;
                    Sprite icon = ResolveItemIcon(entry.orderName);
                    slot.RestoreFilled(entry.customerName, entry.orderName, entry.orderPrice, icon, entry.orderDescription);
                    nextSpawnUnix[entry.slotIndex] = 0;
                }
                else{
                    long next = entry.nextSpawnUnix;
                    if(next <= now) next = now + GetRandomIntervalSeconds();

                    nextSpawnUnix[entry.slotIndex] = next;
                    slot.SetEmpty(next);
                }
            }
        }

        for(int i = 0; i < currentSlots; i++){
            if(nextSpawnUnix[i] > 0) continue;

            if(occupied[i]) continue;

            nextSpawnUnix[i] = now + GetRandomIntervalSeconds();
            if(slots[i] != null) slots[i].SetEmpty(nextSpawnUnix[i]);
        }

        RecountOrders();
        RefreshSlotVisibility();
    }

    Sprite ResolveItemIcon(string itemName){
        if(itemDatabase == null || string.IsNullOrEmpty(itemName)) return null;
        ItemData item = itemDatabase.GetItem(itemName);
        return item != null ? item.itemIcon : null;
    }
    #endregion

    public int UpgradeLevel => upgradeLevel;
    public int CurrentSlots => currentSlots;

    public List<OrderList> GetActiveOrders(){
        List<OrderList> list = new List<OrderList>();
        for(int i = 0; i < currentSlots; i++){
            if(i >= occupied.Length || !occupied[i]) continue;
            if(slots[i] != null) list.Add(slots[i]);
        }
        return list;
    }

    public OrderList GetOrder(int index){
        if(index < 0 || index >= slots.Count) return null;
        return slots[index];
    }

    void IInteractable.Interact(){
        if(PanelManager.Instance != null)
            PanelManager.Instance.ToggleOrderBoard();
    }

    string IInteractable.GetPrompt() => prompt;

    void OnDestroy(){
        if(Instance == this) Instance = null;
    }

    void IInteractable.OnHoverEnter() { }
    void IInteractable.OnHoverExit() { }
}