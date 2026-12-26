using UnityEngine;
using System.Collections.Generic;
using NaughtyAttributes;

public class OrderBoardUI : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private Transform orderParent;
    [SerializeField] private GameObject orderListPrefab;

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool isPanelOpen;

    private readonly List<OrderList> slots = new List<OrderList>();
    private bool built;

    void Start(){
        BuildPool();

        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled += HandlePanelToggled;
        if(OrderBoardManager.Instance != null) OrderBoardManager.Instance.OnOrdersChanged += RefreshAll;

        RefreshAll();
    }

    void OnDestroy(){
        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled -= HandlePanelToggled;
        if(OrderBoardManager.Instance != null) OrderBoardManager.Instance.OnOrdersChanged -= RefreshAll;
    }

    void BuildPool(){
        if(built) return;
        built = true;

        if(orderParent == null){
            Debug.LogWarning("OrderBoardUI: orderParent is not assigned!");
            return;
        }

        if(orderListPrefab == null){
            Debug.LogWarning("OrderBoardUI: orderListPrefab is not assigned!");
            return;
        }

        int maxSlots = OrderBoardManager.Instance != null ? OrderBoardManager.Instance.MaxSlots : 8;

        for(int i = 0; i < maxSlots; i++){
            GameObject obj = Instantiate(orderListPrefab, orderParent);
            obj.name = $"OrderSlot_{i}";

            OrderList slot = obj.GetComponent<OrderList>();
            if(slot == null){
                Debug.LogWarning("OrderBoardUI: slot prefab missing OrderList.");
                Destroy(obj);
                continue;
            }

            slot.SetBoard(OrderBoardManager.Instance);
            slot.SetSlotIndex(i);
            slot.SetEmpty(0);
            obj.SetActive(false);
            slots.Add(slot);
        }
    }

    void HandlePanelToggled(string panelName, bool open){
        if(panelName != "OrderBoard") return;

        isPanelOpen = open;

        if(open) RefreshAll();
    }

    void RefreshAll(){
        if(OrderBoardManager.Instance == null) return;
        if(!isPanelOpen) return;

        OrderBoardManager m = OrderBoardManager.Instance;
        int currentSlots = m.CurrentSlots;

        for(int i = 0; i < slots.Count; i++){
            OrderList slot = slots[i];
            if(slot == null) continue;

            bool inPlay = i < currentSlots;
            slot.gameObject.SetActive(inPlay);

            if(!inPlay) continue;

            OrderBoardManager.OrderSlotData data = m.GetSlotData(i);

            if(data.isFilled){
                Sprite icon = ResolveItemIcon(data.orderName);
                slot.RestoreFilled(data.customerName, data.orderName, data.orderPrice, icon, data.orderDescription);
            }
            else{
                slot.SetEmpty(data.nextSpawnUnix);
            }
        }
    }

    Sprite ResolveItemIcon(string itemName){
        if(OrderBoardManager.Instance == null) return null;

        ItemDatabase db = OrderBoardManager.Instance.ItemDatabase;
        if(db == null || string.IsNullOrEmpty(itemName)) return null;

        ItemData item = db.GetItem(itemName);
        return item != null ? item.itemIcon : null;
    }
}