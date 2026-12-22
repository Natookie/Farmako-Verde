using UnityEngine;
using NaughtyAttributes;
using System.Collections.Generic;

public class ShopUI : MonoBehaviour
{
    public static ShopUI Instance { get; private set; }

    public enum ShopTabMode { Buy, Sell }
    [System.Serializable]
    public class ShopTab
    {
        public string tabName;
        public ShopTabMode mode;
        public CoreButton button;
        public ShopRowList rowList;
    }

    [Header("REFERENCES")]
    [SerializeField] private ShopTab[] tabs;
    [SerializeField] private ItemDatabase itemDatabase;

    [Header("QUICK DEBUG")]
    [SerializeField, ReadOnly] private string shopName;
    [SerializeField, ReadOnly] private int activeTabIndex = 0;

    private ShopConfig currentConfig;
    private InventoryManager IM;

    public ShopTab[] Tabs => tabs;
    public int ActiveTabIndex => activeTabIndex;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Start(){
        IM = InventoryManager.Instance;

        for(int i = 0; i < tabs.Length; i++){
            if(tabs[i].button == null) continue;
            int captured = i;
            tabs[i].button.OnClick.AddListener(() => SelectTab(captured));
        }

        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled += HandlePanelToggled;
    }

    void OnDestroy(){
        for(int i = 0; i < tabs.Length; i++){
            if(tabs[i].button == null) continue;
            tabs[i].button.OnClick.RemoveAllListeners();
        }

        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled -= HandlePanelToggled;
    }

    void HandlePanelToggled(string panelName, bool isOpen){
        if(panelName != "Shop") return;

        if(!isOpen){
            currentConfig = null;
            ClearAllLists();
        }
    }

    public void Open(ShopConfig config){
        if(config == null) return;

        currentConfig = config;
        shopName = config.shopName;

        if(PanelManager.Instance != null) PanelManager.Instance.ShowPanel("Shop");

        int buyIndex = FindTabIndex(ShopTabMode.Buy);
        SelectTab(buyIndex >= 0 ? buyIndex : 0);
        PopulateAll();
    }

    int FindTabIndex(ShopTabMode mode){
        for(int i = 0; i < tabs.Length; i++)
            if(tabs[i].mode == mode) return i;
        return -1;
    }

    public void SelectTab(int index){
        if(index < 0 || index >= tabs.Length) return;

        activeTabIndex = index;

        for(int i = 0; i < tabs.Length; i++){
            bool active = i == index;

            if(tabs[i].button != null) tabs[i].button.SetSelected(active);
            if(tabs[i].rowList != null) tabs[i].rowList.gameObject.SetActive(active);
        }
    }

    void PopulateAll(){
        for(int i = 0; i < tabs.Length; i++) PopulateTab(i);
    }

    void PopulateTab(int index){
        if(currentConfig == null) return;

        ShopTab tab = tabs[index];
        if(tab == null || tab.rowList == null) return;

        if(tab.mode == ShopTabMode.Buy) PopulateBuy(tab.rowList);
        else if(tab.mode == ShopTabMode.Sell) PopulateSell(tab.rowList);
    }

    void PopulateBuy(ShopRowList rowList){
        if(itemDatabase == null) return;

        List<ItemData> all = itemDatabase.GetItemsByCategory(currentConfig.category);
        List<ItemData> valid = new List<ItemData>(all.Count);

        for(int i = 0; i < all.Count; i++){
            ItemData item = all[i];
            if(item == null) continue;
            if(item.buyPrice <= 0) continue;
            if(item.tier > currentConfig.maxTier) continue;
            valid.Add(item);
        }

        rowList.SetItems(valid.Count, (row, i) => {
            row.OnConfirmClicked -= ConfirmBuyRow;
            row.OnConfirmClicked += ConfirmBuyRow;

            ItemData item = valid[i];
            int affordable = GameManager.Instance != null && item.buyPrice > 0
                ? Mathf.Max(1, GameManager.Instance.bicol / item.buyPrice)
                : 1;

            row.Setup(item, item.buyPrice, affordable);
        });
    }

    void PopulateSell(ShopRowList rowList){
        if(IM == null || itemDatabase == null) return;

        List<InventorySaveData> items = IM.GetItemsByCategory(currentConfig.category);
        List<InventorySaveData> valid = new List<InventorySaveData>(items.Count);

        for(int i = 0; i < items.Count; i++){
            InventorySaveData data = items[i];
            ItemData item = IM.GetItemData(data.itemName);
            if(item == null) continue;
            if(item.tier > currentConfig.maxTier) continue;
            if(item.GetSellPrice(itemDatabase.TierTable) <= 0) continue;
            valid.Add(data);
        }

        rowList.SetItems(valid.Count, (row, i) => {
            row.OnConfirmClicked -= ConfirmSellRow;
            row.OnConfirmClicked += ConfirmSellRow;

            InventorySaveData data = valid[i];
            ItemData item = IM.GetItemData(data.itemName);
            int price = item.GetSellPrice(itemDatabase.TierTable);

            row.Setup(item, price, data.quantity);
        });
    }

    void ConfirmBuyRow(ShopRowUI row){
        if(row == null || row.ItemData == null) return;
        if(GameManager.Instance == null || IM == null) return;
        if(GameManager.Instance.bicol < row.TotalPrice) return;

        GameManager.Instance.AddBicol(-row.TotalPrice);
        IM.AddItem(row.ItemData.itemName, row.Quantity);

        PopulateAll();
    }

    void ConfirmSellRow(ShopRowUI row){
        if(row == null || row.ItemData == null) return;
        if(GameManager.Instance == null || IM == null) return;
        if(IM.GetItemQuantity(row.ItemData.itemName) < row.Quantity) return;

        IM.RemoveItem(row.ItemData.itemName, row.Quantity);
        GameManager.Instance.AddBicol(row.TotalPrice);

        PopulateAll();
    }

    void ClearAllLists(){
        for(int i = 0; i < tabs.Length; i++){
            if(tabs[i].rowList != null) tabs[i].rowList.Clear();
        }
    }
}