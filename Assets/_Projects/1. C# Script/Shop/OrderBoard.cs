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
    [SerializeField] private int currentSlots;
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
    [ReadOnly] public float nextSpawnTimer;
    [ReadOnly] public bool isSpawnRollActive;
    [ReadOnly] public int currentSpawnRoll;

    private List<OrderList> activeOrders = new List<OrderList>();
    private float spawnRollTimer;
    private string lastCustomerName;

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
    }

    void Update(){
        HandleOrderSpawning();
    }

    void HandleOrderSpawning(){
        if(orderCount >= currentSlots) return;
        if(isSpawnRollActive) return;

        nextSpawnTimer -= Time.deltaTime;
        if(nextSpawnTimer > 0f) return;

        nextSpawnTimer = Random.Range(minSpawnInterval, maxSpawnInterval);
        StartSpawnRoll();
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
        Invoke(nameof(RollForSpawn), spawnRollTimer);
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
        if(orderCount >= currentSlots){
            if(showDebug) Debug.Log("Board is full!");
            return;
        }

        if(itemDatabase == null){
            Debug.LogWarning("Item database is not assigned!");
            return;
        }

        if(customerDatabase == null){
            Debug.LogWarning("Customer database is not assigned!");
            return;
        }

        if(orderListPrefab == null){
            Debug.LogWarning("OrderList prefab is not assigned!");
            return;
        }

        if(orderParent == null){
            Debug.LogWarning("Order parent transform is not assigned!");
            return;
        }

        List<ItemData> availableItems = itemDatabase.GetItemsByCategory(orderCategory);
        if(availableItems == null || availableItems.Count == 0){
            Debug.LogWarning($"No items found in category: {orderCategory}");
            return;
        }

        int randomIndex = Random.Range(0, availableItems.Count);
        ItemData randomItem = availableItems[randomIndex];
        string customerName = PickCustomerName();

        GameObject newOrder = Instantiate(orderListPrefab, orderParent);
        newOrder.name = "OrderList";
        orderCount++;

        OrderList orderList = newOrder.GetComponent<OrderList>();
        if(orderList != null){
            orderList.SetOrderItem(customerName, randomItem.itemName, randomItem.sellPrice, randomItem.itemIcon);
            orderList.SetOrderData(randomItem, this);
            activeOrders.Add(orderList);

            if(showDebug) Debug.Log($"Order created: {randomItem.itemName} for {customerName} (${randomItem.sellPrice})");
        }
        else{
            Debug.LogWarning("OrderList component not found on instantiated prefab!");
            Destroy(newOrder);
            orderCount--;
        }
    }

    public void CompleteOrder(OrderList order){
        if(order == null) return;

        if(activeOrders.Contains(order)){
            activeOrders.Remove(order);
            orderCount--;

            if(GameManager.Instance != null)
                GameManager.Instance.AddBicol(order.GetPrice());

            if(showDebug) Debug.Log($"Order completed! +${order.GetPrice()}");

            Destroy(order.gameObject);
        }
        else Debug.LogWarning("Order not found in active orders list!");
    }

    public void CompleteOrder(int index){
        if(index >= 0 && index < activeOrders.Count) CompleteOrder(activeOrders[index]);
        else Debug.LogWarning($"Invalid order index: {index}");
    }

    public void CompleteAllOrders(){
        if(activeOrders.Count == 0){
            if(showDebug) Debug.Log("No orders to complete!");
            return;
        }

        List<OrderList> ordersToComplete = new List<OrderList>(activeOrders);
        foreach(OrderList order in ordersToComplete)
            CompleteOrder(order);

        if(showDebug) Debug.Log($"Completed all {ordersToComplete.Count} orders!");
    }

    public void DiscardOrder(OrderList order){
        if(order == null) return;

        if(activeOrders.Contains(order)){
            activeOrders.Remove(order);
            orderCount--;

            if(showDebug) Debug.Log($"Order discarded: {order.GetPrice()} (no penalty)");

            Destroy(order.gameObject);
        }
        else Debug.LogWarning("Order not found in active orders list!");
    }

    public void DiscardOrder(int index){
        if(index >= 0 && index < activeOrders.Count) DiscardOrder(activeOrders[index]);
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

        if(showDebug) Debug.Log($"Order board upgraded! Slots: {currentSlots} (Level {upgradeLevel})");
    }

    #region SAVE/LOAD
    public List<OrderSaveData> GetOrdersForSave(){
        List<OrderSaveData> saveList = new List<OrderSaveData>();
        foreach(OrderList order in activeOrders){
            if(order == null) continue;
            saveList.Add(new OrderSaveData{
                orderName = order.OrderName,
                orderPrice = order.GetPrice(),
                customerName = order.CustomerName
            });
        }
        return saveList;
    }

    public void LoadFromSave(int level, int slots, float timer, List<OrderSaveData> orders){
        CancelInvoke(nameof(RollForSpawn));
        isSpawnRollActive = false;
        currentSpawnRoll = 0;

        foreach(OrderList order in activeOrders)
            if(order != null) Destroy(order.gameObject);
        activeOrders.Clear();

        upgradeLevel = Mathf.Clamp(level, 0, 2);
        currentSlots = Mathf.Max(1, slots);
        nextSpawnTimer = Mathf.Max(1f, timer);

        if(orderListPrefab == null || orderParent == null){
            orderCount = 0;
            return;
        }

        if(orders == null) orders = new List<OrderSaveData>();

        foreach(OrderSaveData orderData in orders){
            if(orderData == null) continue;

            GameObject newOrder = Instantiate(orderListPrefab, orderParent);
            newOrder.name = "OrderList";

            OrderList orderList = newOrder.GetComponent<OrderList>();
            if(orderList == null){
                Destroy(newOrder);
                continue;
            }

            Sprite icon = ResolveItemIcon(orderData.orderName);
            orderList.SetOrderItem(orderData.customerName, orderData.orderName, orderData.orderPrice, icon);
            orderList.SetOrderData(null, this);
            activeOrders.Add(orderList);
        }

        orderCount = activeOrders.Count;
    }

    Sprite ResolveItemIcon(string itemName){
        if(itemDatabase == null || string.IsNullOrEmpty(itemName)) return null;

        ItemData item = itemDatabase.GetItem(itemName);
        return item != null ? item.itemIcon : null;
    }
    #endregion

    public int UpgradeLevel => upgradeLevel;
    public int CurrentSlots => currentSlots;
    public float NextSpawnTimer => nextSpawnTimer;
    public List<OrderList> GetActiveOrders() => new List<OrderList>(activeOrders);

    public OrderList GetOrder(int index){
        if(index >= 0 && index < activeOrders.Count) return activeOrders[index];
        return null;
    }

    void IInteractable.Interact(){
        if(PanelManager.Instance != null)
            PanelManager.Instance.ToggleOrderBoard();
 
    }

    string IInteractable.GetPrompt() => prompt;

    void OnDestroy(){
        if(Instance == this) Instance = null;
        CancelInvoke(nameof(RollForSpawn));
        activeOrders.Clear();
        isSpawnRollActive = false;
    }
}