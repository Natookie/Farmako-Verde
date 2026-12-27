using UnityEngine;
using NaughtyAttributes;
using System.Collections.Generic;
using Nova;
using System;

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
    [SerializeField] private CoreSearchField searchField;

    [Header("TOP ROW")]
    [SerializeField] private UIBlock2D merchantPotrait;
    [SerializeField] private TextBlock shopLabel;
    [SerializeField] private TextBlock shopDescription;

    [Header("QUICK DEBUG")]
    [SerializeField, ReadOnly] private string shopName;
    [SerializeField, ReadOnly] private int activeTabIndex = 0;

    private ShopConfig currentConfig;
    private InventoryManager IM;
    private readonly Dictionary<string, int> savedQty = new Dictionary<string, int>();
    private bool[] tabDirty;

    public ShopTab[] Tabs => tabs;
    public int ActiveTabIndex => activeTabIndex;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        tabDirty = new bool[tabs != null ? tabs.Length : 0];
    }

    void Start(){
        IM = InventoryManager.Instance;

        for(int i = 0; i < tabs.Length; i++){
            if(tabs[i].button == null) continue;
            int captured = i;
            tabs[i].button.OnClick.AddListener(() => SelectTab(captured));
        }

        if(searchField != null) searchField.OnQueryChanged += HandleSearchChanged;
        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled += HandlePanelToggled;
    }

    void OnDestroy(){
        for(int i = 0; i < tabs.Length; i++){
            if(tabs[i].button == null) continue;
            tabs[i].button.OnClick.RemoveAllListeners();
        }

        if(searchField != null) searchField.OnQueryChanged -= HandleSearchChanged;
        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled -= HandlePanelToggled;
    }

    void HandlePanelToggled(string panelName, bool isOpen){
        if(panelName != "Shop") return;

        if(!isOpen){
            currentConfig = null;
            savedQty.Clear();
            ClearAllLists();
            ClearDirty();
        }
    }

    void HandleSearchChanged(string query){
        if(currentConfig == null) return;
        SnapshotActiveQuantities();

        for(int i = 0; i < tabs.Length; i++){
            if(i == activeTabIndex){
                PopulateTab(i);
                SetDirty(i, false);
            }
            else SetDirty(i, true);
        }

        RefreshTabInteractable();
    }

    public void Open(ShopConfig config){
        if(config == null) return;

        currentConfig = config;
        shopName = config.shopName;
        savedQty.Clear();

        if(searchField != null) searchField.Clear(notify: false);
        if(PanelManager.Instance != null) PanelManager.Instance.ShowPanel("Shop");

        PopulateAll();

        int defaultIndex = 0;
        for(int i = 0; i < tabs.Length; i++){
            if(tabs[i].rowList != null && tabs[i].rowList.Rows.Count > 0){
                defaultIndex = i;
                break;
            }
        }

        SelectTab(defaultIndex);
    }

    public void SetTopRow(ShopConfig config){
        merchantPotrait.SetImage(config.speaker.GetPortrait(0));
        shopLabel.Text = config.shopName;
        int rng = UnityEngine.Random.Range(0, config.shopDescription.Length);
        shopDescription.Text = config.shopDescription[rng];
    }

    public void SelectTab(int index){
        if(index < 0 || index >= tabs.Length) return;

        activeTabIndex = index;

        for(int i = 0; i < tabs.Length; i++){
            bool active = i == index;

            if(tabs[i].button != null) tabs[i].button.SetSelected(active);
            if(tabs[i].rowList != null) tabs[i].rowList.gameObject.SetActive(active);
        }

        if(currentConfig != null && IsDirty(index)){
            PopulateTab(index);
            SetDirty(index, false);
            RefreshTabInteractable();
        }
    }

    int FindTabIndex(ShopTabMode mode){
        for(int i = 0; i < tabs.Length; i++)
            if(tabs[i].mode == mode) return i;
        return -1;
    }

    ShopRowList FindList(ShopTabMode mode){
        int index = FindTabIndex(mode);
        if(index < 0) return null;
        return tabs[index].rowList;
    }

    void SnapshotActiveQuantities(){
        for(int i = 0; i < tabs.Length; i++){
            ShopRowList list = tabs[i].rowList;
            if(list == null) continue;

            IReadOnlyList<ShopRowUI> rows = list.Rows;
            for(int r = 0; r < rows.Count; r++){
                ShopRowUI row = rows[r];
                if(row == null || row.ItemData == null) continue;
                savedQty[row.ItemData.itemName] = row.Quantity;
            }
        }
    }

    int GetSavedQty(string itemName){
        return savedQty.TryGetValue(itemName, out int q) ? q : 1;
    }

    void PopulateAll(){
        for(int i = 0; i < tabs.Length; i++){
            PopulateTab(i);
            SetDirty(i, false);
        }
        RefreshTabInteractable();
    }

    void PopulateTab(int index){
        if(currentConfig == null) return;
        if(index < 0 || index >= tabs.Length) return;

        ShopTab tab = tabs[index];
        if(tab == null || tab.rowList == null) return;

        if(tab.mode == ShopTabMode.Buy) PopulateBuy(tab.rowList);
        else PopulateSell(tab.rowList);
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
            if(searchField != null && !searchField.Matches(item.itemName)) continue;
            valid.Add(item);
        }

        rowList.SetItems(valid.Count, (row, i) => {
            row.OnConfirmClicked -= ConfirmBuyRow;
            row.OnConfirmClicked += ConfirmBuyRow;

            ItemData item = valid[i];
            int affordable = GameManager.Instance != null && item.buyPrice > 0
                ? Mathf.Max(1, GameManager.Instance.bicol / item.buyPrice)
                : 1;

            row.Setup(item, item.buyPrice, affordable, false);
            row.SetQty(Mathf.Min(GetSavedQty(item.itemName), row.MaxQty));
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
            if(searchField != null && !searchField.Matches(item.itemName)) continue;
            valid.Add(data);
        }

        rowList.SetItems(valid.Count, (row, i) => {
            row.OnConfirmClicked -= ConfirmSellRow;
            row.OnConfirmClicked += ConfirmSellRow;

            InventorySaveData data = valid[i];
            ItemData item = IM.GetItemData(data.itemName);
            int price = item.GetSellPrice(itemDatabase.TierTable);

            row.Setup(item, price, data.quantity, true);
            row.SetQty(Mathf.Min(GetSavedQty(item.itemName), row.MaxQty));
        });
    }

    void ConfirmBuyRow(ShopRowUI row){
        if(row == null || row.ItemData == null) return;
        if(GameManager.Instance == null || IM == null) return;
        if(GameManager.Instance.bicol < row.TotalPrice) return;

        string itemName = row.ItemData.itemName;
        int quantity = row.Quantity;

        GameManager.Instance.AddBicol(-row.TotalPrice);
        IM.AddItem(itemName, quantity);

        SnapshotActiveQuantities();
        savedQty.Remove(itemName);

        RefreshBuyCaps();
        RefreshSellCapFor(itemName);

        if(!SellListHasItem(itemName)) RepopulateSellOnly();

        RefreshTabInteractable();
    }

    void ConfirmSellRow(ShopRowUI row){
        if(row == null || row.ItemData == null) return;
        if(GameManager.Instance == null || IM == null) return;

        string itemName = row.ItemData.itemName;
        int quantity = row.Quantity;
        int payout = row.TotalPrice;

        if(IM.GetItemQuantity(itemName) < quantity) return;

        IM.RemoveItem(itemName, quantity);
        GameManager.Instance.AddBicol(payout);

        SnapshotActiveQuantities();
        savedQty.Remove(itemName);

        RefreshBuyCaps();
        RefreshSellCapFor(itemName);

        if(IM.GetItemQuantity(itemName) <= 0) RepopulateSellOnly();

        RefreshTabInteractable();
    }

    bool SellListHasItem(string itemName){
        ShopRowList list = FindList(ShopTabMode.Sell);
        if(list == null) return false;

        IReadOnlyList<ShopRowUI> rows = list.Rows;
        for(int i = 0; i < rows.Count; i++){
            ShopRowUI row = rows[i];
            if(row == null || row.ItemData == null) continue;
            if(row.ItemData.itemName == itemName) return true;
        }
        return false;
    }

    void RefreshBuyCaps(){
        ShopRowList list = FindList(ShopTabMode.Buy);
        if(list == null) return;

        IReadOnlyList<ShopRowUI> rows = list.Rows;
        for(int i = 0; i < rows.Count; i++){
            ShopRowUI row = rows[i];
            if(row == null || row.ItemData == null) continue;

            int affordable = GameManager.Instance != null && row.ItemData.buyPrice > 0
                ? Mathf.Max(1, GameManager.Instance.bicol / row.ItemData.buyPrice)
                : 1;

            row.SetMaxQty(affordable);
        }
    }

    void RefreshSellCapFor(string itemName){
        ShopRowList list = FindList(ShopTabMode.Sell);
        if(list == null || IM == null) return;

        IReadOnlyList<ShopRowUI> rows = list.Rows;
        for(int i = 0; i < rows.Count; i++){
            ShopRowUI row = rows[i];
            if(row == null || row.ItemData == null) continue;
            if(row.ItemData.itemName != itemName) continue;

            row.SetMaxQty(IM.GetItemQuantity(itemName));
            break;
        }
    }

    void RepopulateSellOnly(){
        ShopRowList list = FindList(ShopTabMode.Sell);
        if(list == null) return;
        PopulateSell(list);
    }

    void RefreshTabInteractable(){
        for(int i = 0; i < tabs.Length; i++){
            if(tabs[i].button == null) continue;
            if(i == activeTabIndex){
                tabs[i].button.SetInteractable(true);
                continue;
            }
            if(IsDirty(i)) continue;

            bool hasItems = tabs[i].rowList != null && tabs[i].rowList.Rows.Count > 0;
            tabs[i].button.SetInteractable(hasItems);
        }
    }

    void ClearAllLists(){
        for(int i = 0; i < tabs.Length; i++){
            if(tabs[i].rowList != null) tabs[i].rowList.Clear();
        }
    }

    bool IsDirty(int index){
        if(tabDirty == null || index < 0 || index >= tabDirty.Length) return false;
        return tabDirty[index];
    }

    void SetDirty(int index, bool value){
        if(tabDirty == null || index < 0 || index >= tabDirty.Length) return;
        tabDirty[index] = value;
    }

    void ClearDirty(){
        if(tabDirty == null) return;
        for(int i = 0; i < tabDirty.Length; i++) tabDirty[i] = false;
    }
}