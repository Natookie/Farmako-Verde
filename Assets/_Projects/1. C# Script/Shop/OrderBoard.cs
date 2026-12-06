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
    [SerializeField] private GameObject emptySlotPrefab;

    [Header("ORDER SETTINGS")]
    [SerializeField] private ItemCategory orderCategory = ItemCategory.Potions;

    [Header("SLOT SETTINGS")]
    [SerializeField] private int maxSlots = 8;
    [SerializeField] private int currentSlots = 5;
    [SerializeField] private int upgradeLevel;

    [Header("ORDER SPAWNING")]
    [SerializeField] private float minSpawnInterval;
    [SerializeField] private float maxSpawnInterval;
    [SerializeField] private float minSpawnChance;
    [SerializeField] private float maxSpawnChance;
    [SerializeField] private int maxSpawnRolls;

    [Header("QUICK DEBUG")]
    [SerializeField] private bool showDebug;
    [ReadOnly] public int orderCount;
    [ReadOnly] public long nextSpawnUnix;
    [ReadOnly] public bool isSpawnRollActive;
    [ReadOnly] public int currentSpawnRoll;

    private readonly List<OrderList> orderSlots = new List<OrderList>();
    private readonly List<GameObject> emptySlots = new List<GameObject>();
    private readonly bool[] slotOccupied = new bool[0];

    private float spawnRollTimer;
    private string lastCustomerName;

    private bool[] occupied = new bool[0];

    [Button("Reset Value", EButtonEnableMode.Always)]
    public void ResetValue(){
        orderCategory = ItemCategory.Potions;
        currentSlots = 5;
        upgradeLevel = 0;
        minSpawnInterval = 300f;
        maxSpawnInterval = 900f;
        minSpawnChance = 10f;
        maxSpawnChance = 100f;
        maxSpawnRolls = 4;
    }

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        if(currentSlots <= 0) currentSlots = 5;
        if(maxSlots < currentSlots) maxSlots = currentSlots;

        occupied = new bool[maxSlots];

        BuildPool();
        ScheduleNextSpawn();
    }

    void Update(){
        HandleOrderSpawning();

        if(isSpawnRollActive){
            spawnRollTimer -= Time.deltaTime;
            if(spawnRollTimer <= 0f) RollForSpawn();
        }
    }

    void HandleOrderSpawning(){
        if(orderCount >= currentSlots) return;
        if(isSpawnRollActive) return;

        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if(now < nextSpawnUnix) return;

        ScheduleNextSpawn();
        StartSpawnRoll();
    }

    void ScheduleNextSpawn(){
        float interval = Random.Range(minSpawnInterval, maxSpawnInterval);
        nextSpawnUnix = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + (long)interval;
    }

    void StartSpawnRoll(){
        isSpawnRollActive = true;
        currentSpawnRoll = 0;
        spawnRollTimer = 0f;
        RollForSpawn();
    }

    void RollForSpawn(){
        if(!isActiveAndEnabled){
            isSpawnRollActive = false;
            return;
        }

        if(orderCount >= currentSlots){
            isSpawnRollActive = false;
            return;
        }

        float emptyRatio = 1f - ((float)orderCount / currentSlots);
        float spawnChance = Mathf.Lerp(minSpawnChance, maxSpawnChance, emptyRatio);
        float roll = Random.Range(0f, 100f);

        if(showDebug) Debug.Log($"Spawn roll {currentSpawnRoll + 1}: {roll:F1}% / {spawnChance:F1}% (empty: {emptyRatio * 100:F0}%)");

        if(roll <= spawnChance){
            CreateOrder();
            isSpawnRollActive = false;
            return;
        }

        currentSpawnRoll++;
        if(currentSpawnRoll >= maxSpawnRolls){
            isSpawnRollActive = false;
            if(showDebug) Debug.Log("All spawn rolls failed!");
            return;
        }

        spawnRollTimer = Random.Range(1f, 3f);
    }

    void BuildPool(){
        if(orderParent == null){
            Debug.LogWarning("OrderBoard: orderParent is not assigned!");
            return;
        }

        if(orderListPrefab == null){
            Debug.LogWarning("OrderBoard: orderListPrefab is not assigned!");
            return;
        }

        if(emptySlotPrefab == null){
            Debug.LogWarning("OrderBoard: emptySlotPrefab is not assigned!");
            return;
        }

        for(int i = 0; i < maxSlots; i++){
            GameObject orderObj = Instantiate(orderListPrefab, orderParent);
            orderObj.name = $"OrderSlot_{i}";
            OrderList orderList = orderObj.GetComponent<OrderList>();

            if(orderList != null){
                orderList.SetBoard(this);
                orderSlots.Add(orderList);
            }

            orderObj.SetActive(false);
        }

        for(int i = 0; i < maxSlots; i++){
            GameObject emptyObj = Instantiate(emptySlotPrefab, orderParent);
            emptyObj.name = $"EmptySlot_{i}";
            emptySlots.Add(emptyObj);
        }

        RefreshSlotVisibility();
    }

    void RefreshSlotVisibility(){
        for(int i = 0; i < maxSlots; i++){
            bool inPlay = i < currentSlots;
            bool isOccupied = occupied != null && i < occupied.Length && occupied[i];

            if(i < orderSlots.Count && orderSlots[i] != null)
                orderSlots[i].gameObject.SetActive(inPlay && isOccupied);

            if(i < emptySlots.Count && emptySlots[i] != null)
                emptySlots[i].SetActive(inPlay && !isOccupied);
        }
    }

    int FindFirstEmptySlot(){
        for(int i = 0; i < currentSlots; i++){
            if(i >= occupied.Length) return -1;
            if(!occupied[i]) return i;
        }
        return -1;
    }

    int FindSlotIndex(OrderList order){
        for(int i = 0; i < orderSlots.Count; i++){
            if(orderSlots[i] == order) return i;
        }
        return -1;
    }

    void RecountOrders(){
        int count = 0;
        for(int i = 0; i < occupied.Length; i++) if(occupied[i]) count++;
        orderCount = count;
    }

    string PickCustomerName(){
        if(customerDatabase == null) return "Customer";

        string name = customerDatabase.GetRandomName();
        if(customerDatabase.Count > 1 && name == lastCustomerName)
            name = customerDatabase.GetRandomName();

        lastCustomerName = name;
        return name;
    }

    [Button("Force Create Order", EButtonEnableMode.Playmode)]
    public void CreateOrder(){
        if(itemDatabase == null){
            Debug.LogWarning("Item database is not assigned!");
            return;
        }

        if(customerDatabase == null){
            Debug.LogWarning("Customer database is not assigned!");
            return;
        }

        int slot = FindFirstEmptySlot();
        if(slot < 0){
            if(showDebug) Debug.Log("Board is full!");
            return;
        }

        List<ItemData> availableItems = itemDatabase.GetItemsByCategory(orderCategory);
        if(availableItems == null || availableItems.Count == 0){
            Debug.LogWarning($"No items found in category: {orderCategory}");
            return;
        }

        ItemData randomItem = availableItems[Random.Range(0, availableItems.Count)];
        string customerName = PickCustomerName();

        OrderList orderList = orderSlots[slot];
        if(orderList == null){
            Debug.LogWarning($"OrderBoard: slot {slot} has no OrderList.");
            return;
        }

        occupied[slot] = true;
        orderList.SetOrderItem(customerName, randomItem.itemName, randomItem.sellPrice, randomItem.itemIcon);
        orderList.SetOrderData(randomItem, this);

        RecountOrders();
        RefreshSlotVisibility();

        if(showDebug) Debug.Log($"Order created in slot {slot}: {randomItem.itemName} for {customerName} (${randomItem.sellPrice})");
    }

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
        RecountOrders();
        RefreshSlotVisibility();

        if(showDebug) Debug.Log($"Order completed in slot {slot}! +${order.GetPrice()}");
    }

    public void CompleteOrder(int index){
        if(index >= 0 && index < orderSlots.Count) CompleteOrder(orderSlots[index]);
        else Debug.LogWarning($"Invalid order index: {index}");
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

    public void DiscardOrder(OrderList order){
        if(order == null) return;

        int slot = FindSlotIndex(order);
        if(slot < 0){
            Debug.LogWarning("Order not found in active slots!");
            return;
        }

        if(!occupied[slot]) return;

        occupied[slot] = false;
        RecountOrders();
        RefreshSlotVisibility();

        if(showDebug) Debug.Log($"Order discarded in slot {slot} (no penalty)");
    }

    public void DiscardOrder(int index){
        if(index >= 0 && index < orderSlots.Count) DiscardOrder(orderSlots[index]);
        else Debug.LogWarning($"Invalid order index: {index}");
    }

    public void UpgradeSlots(){
        if(upgradeLevel >= 2){
            if(showDebug) Debug.Log("Max upgrade level reached!");
            return;
        }

        upgradeLevel++;
        currentSlots = upgradeLevel switch{
            0 => 5,
            1 => 6,
            2 => 8,
            _ => 8
        };

        if(currentSlots > maxSlots) currentSlots = maxSlots;

        RefreshSlotVisibility();

        if(showDebug) Debug.Log($"Order board upgraded! Slots: {currentSlots} (Level {upgradeLevel})");
    }

    #region SAVE/LOAD
    public List<OrderSaveData> GetOrdersForSave(){
        List<OrderSaveData> saveList = new List<OrderSaveData>();

        for(int i = 0; i < currentSlots; i++){
            if(i >= occupied.Length || !occupied[i]) continue;

            OrderList order = orderSlots[i];
            if(order == null) continue;

            saveList.Add(new OrderSaveData{
                slotIndex = i,
                orderName = order.OrderName,
                orderPrice = order.GetPrice(),
                customerName = order.CustomerName,
                orderDescription = order.OrderDescription
            });
        }

        return saveList;
    }

    public void LoadFromSave(int level, int slots, long savedNextSpawnUnix, List<OrderSaveData> orders){
        isSpawnRollActive = false;
        currentSpawnRoll = 0;
        spawnRollTimer = 0f;

        upgradeLevel = Mathf.Clamp(level, 0, 2);
        currentSlots = Mathf.Clamp(slots, 1, maxSlots);

        for(int i = 0; i < occupied.Length; i++) occupied[i] = false;

        if(orders != null){
            foreach(OrderSaveData orderData in orders){
                if(orderData == null) continue;
                if(orderData.slotIndex < 0 || orderData.slotIndex >= maxSlots) continue;

                OrderList order = orderSlots[orderData.slotIndex];
                if(order == null) continue;

                Sprite icon = ResolveItemIcon(orderData.orderName);
                order.RestoreOrder(orderData.customerName, orderData.orderName, orderData.orderPrice, icon, orderData.orderDescription);

                occupied[orderData.slotIndex] = true;
            }
        }

        RecountOrders();
        RefreshSlotVisibility();

        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if(savedNextSpawnUnix <= now){
            if(orderCount < currentSlots && FindFirstEmptySlot() >= 0){
                ScheduleNextSpawn();
                StartSpawnRoll();
            }
            else{
                nextSpawnUnix = savedNextSpawnUnix;
            }
        }
        else{
            nextSpawnUnix = savedNextSpawnUnix;
        }
    }

    Sprite ResolveItemIcon(string itemName){
        if(itemDatabase == null || string.IsNullOrEmpty(itemName)) return null;

        ItemData item = itemDatabase.GetItem(itemName);
        return item != null ? item.itemIcon : null;
    }
    #endregion

    public int UpgradeLevel => upgradeLevel;
    public int CurrentSlots => currentSlots;
    public long NextSpawnUnix => nextSpawnUnix;

    public List<OrderList> GetActiveOrders(){
        List<OrderList> list = new List<OrderList>();
        for(int i = 0; i < currentSlots; i++){
            if(i >= occupied.Length || !occupied[i]) continue;
            if(orderSlots[i] != null) list.Add(orderSlots[i]);
        }
        return list;
    }

    public OrderList GetOrder(int index){
        if(index < 0 || index >= orderSlots.Count) return null;
        return orderSlots[index];
    }

    void IInteractable.Interact(){
        if(PanelManager.Instance != null)
            PanelManager.Instance.ToggleOrderBoard();
    }

    string IInteractable.GetPrompt() => prompt;

    void OnDestroy(){
        if(Instance == this) Instance = null;
        isSpawnRollActive = false;
    }
}