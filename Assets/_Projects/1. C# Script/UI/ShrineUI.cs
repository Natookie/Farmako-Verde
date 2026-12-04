using UnityEngine;
using System.Collections.Generic;
using Nova;
using NaughtyAttributes;

public class ShrineUI : MonoBehaviour
{
    public static ShrineUI Instance { get; private set; }

    [Header("OFFER LIST")]
    [SerializeField] private Transform offerListParent;
    [SerializeField] private Color offerableBorderColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private Color selectedBorderColor = new Color(0.4f, 0.9f, 0.4f);
    [SerializeField] private Color ritualBorderColor = new Color(0.5f, 0.5f, 0.5f);

    [Header("RITUAL DISPLAY")]
    [SerializeField] private UIBlock2D eggIconBlock;
    [SerializeField] private TextBlock eggNameText;
    [SerializeField] private TextBlock ritualTimeText;
    [SerializeField] private Transform ritualLootParent;
    [SerializeField] private CoreButton collectButton;

    [Header("LOOT SLOT")]
    [SerializeField] private float lootSlotWidth = 100f;
    [SerializeField] private float lootTextSize = 200f;

    [Header("DEBUG")]
    [ReadOnly] public int offerableCount;
    [ReadOnly] public int lastDisplayedSeconds;

    private GameObject cachedSlotPrefab;
    private List<ItemSlotUI> spawnedOffers = new List<ItemSlotUI>();
    private List<ItemSlotUI> spawnedLootSlots = new List<ItemSlotUI>();
    private ItemSlotUI selectedOffer;
    private bool isPanelOpen;
    private int lastSecondsCache = -1;
    private bool lastReadyState;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Start(){
        if(GameAssets.Instance != null) cachedSlotPrefab = GameAssets.Instance.itemSlotPrefab;
        if(cachedSlotPrefab == null) Debug.LogError("GameAssets.itemSlotPrefab is not assigned!");

        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled += HandlePanelToggled;
        if(ShrineManager.Instance != null) ShrineManager.Instance.OnShrineChanged += HandleShrineChanged;
        if(InventoryManager.Instance != null) InventoryManager.Instance.OnInventoryChanged += HandleInventoryChanged;

        if(collectButton != null) collectButton.OnClick.AddListener(OnCollectClicked);
    }

    void OnDestroy(){
        if(PanelManager.Instance != null)
            PanelManager.Instance.OnPanelToggled -= HandlePanelToggled;
        if(ShrineManager.Instance != null)
            ShrineManager.Instance.OnShrineChanged -= HandleShrineChanged;
        if(InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged -= HandleInventoryChanged;
    }

    void Update(){
        if(!isPanelOpen) return;
        if(ShrineManager.Instance == null) return;
        if(!ShrineManager.Instance.isRitualActive) return;

        ShrineRitual r = ShrineManager.Instance.currentRitual;
        if(r == null || ritualTimeText == null) return;

        if(r.isReady){
            ritualTimeText.Text = "Ready to collect";
            lastSecondsCache = -1;
            lastDisplayedSeconds = -1;

            if(!lastReadyState){
                lastReadyState = true;
                UpdateCollectButton();
            }
            return;
        }

        lastReadyState = false;

        int seconds = Mathf.CeilToInt(r.remainingTime);
        lastDisplayedSeconds = seconds;
        if(seconds != lastSecondsCache){
            lastSecondsCache = seconds;
            ritualTimeText.Text = $"Time remaining: {seconds}s";
        }
    }

    void HandlePanelToggled(string panelName, bool isOpen){
        if(panelName != "Shrine") return;

        isPanelOpen = isOpen;
        if(isOpen){
            lastSecondsCache = -1;
            lastReadyState = false;
            RefreshOffers();
            AutoSelectOnOpen();
            RefreshRitual();
            UpdateCollectButton();
        }
        else{
            ClearSelection();
        }
    }

    void HandleShrineChanged(){
        RefreshOffers();
        AutoSelectAfterChange();
        RefreshRitual();
        UpdateCollectButton();
    }

    void HandleInventoryChanged(){
        if(!isPanelOpen) return;
        RefreshOffers();
        AutoSelectAfterChange();
        RefreshRitual();
        UpdateCollectButton();
    }

    #region OFFER LIST
    void RefreshOffers(){
        if(offerListParent == null) return;
        ClearOffers();

        if(InventoryManager.Instance == null) return;
        if(cachedSlotPrefab == null) return;

        ShrineManager sm = ShrineManager.Instance;
        bool ritualActive = sm != null && sm.isRitualActive;
        ShrineRitual ritual = ritualActive ? sm.currentRitual : null;
        string ritualEggName = ritual != null ? ritual.itemName : null;

        List<InventorySaveData> items = InventoryManager.Instance.GetItemsByCategory(ItemCategory.Eggs);
        offerableCount = items.Count;

        if(ritualActive && !string.IsNullOrEmpty(ritualEggName)){
            bool inInventory = false;
            foreach(InventorySaveData data in items){
                if(data.itemName == ritualEggName){ inInventory = true; break; }
            }

            if(!inInventory){
                ItemData ritualEgg = InventoryManager.Instance.GetItemData(ritualEggName);
                if(ritualEgg != null) SpawnOfferSlot(ritualEgg, null, true);
            }
        }

        foreach(InventorySaveData data in items){
            ItemData item = InventoryManager.Instance.GetItemData(data.itemName);
            if(item == null) continue;

            bool isRitualEgg = ritualActive && data.itemName == ritualEggName;
            SpawnOfferSlot(item, data, isRitualEgg);
        }
    }

    void SpawnOfferSlot(ItemData item, InventorySaveData data, bool isRitualEgg){
        GameObject slot = Instantiate(cachedSlotPrefab, offerListParent);
        ItemSlotUI slotUI = slot.GetComponent<ItemSlotUI>();
        if(slotUI == null){
            Destroy(slot);
            return;
        }

        slotUI.Setup(item, data, SlotType.ShrineOffer);
        slotUI.SetSlotIndex(spawnedOffers.Count);

        ShrineManager sm = ShrineManager.Instance;
        bool ritualActive = sm != null && sm.isRitualActive;

        if(ritualActive){
            slotUI.SetInteractable(false);
            slotUI.SetBorderColor(ritualBorderColor);
        }
        else{
            slotUI.SetInteractable(true);
            slotUI.SetBorderColor(offerableBorderColor);
        }

        spawnedOffers.Add(slotUI);
    }

    void ClearOffers(){
        foreach(ItemSlotUI slot in spawnedOffers)
            if(slot != null) Destroy(slot.gameObject);
        spawnedOffers.Clear();
        selectedOffer = null;
    }

    void AutoSelectOnOpen(){
        ShrineManager sm = ShrineManager.Instance;
        if(sm != null && sm.isRitualActive) return;
        if(spawnedOffers.Count == 0) return;
        SelectOffer(spawnedOffers[0]);
    }

    void AutoSelectAfterChange(){
        ShrineManager sm = ShrineManager.Instance;

        if(sm != null && sm.isRitualActive){
            selectedOffer = null;
            return;
        }

        if(spawnedOffers.Count == 0){
            selectedOffer = null;
            return;
        }

        if(selectedOffer != null && spawnedOffers.Contains(selectedOffer)){
            SelectOffer(selectedOffer);
            return;
        }

        SelectOffer(spawnedOffers[0]);
    }

    void SelectOffer(ItemSlotUI slot){
        ShrineManager sm = ShrineManager.Instance;
        if(sm != null && sm.isRitualActive) return;

        selectedOffer = slot;

        for(int i = 0; i < spawnedOffers.Count; i++){
            ItemSlotUI s = spawnedOffers[i];
            if(s == null) continue;
            s.SetBorderColor(s == selectedOffer ? selectedBorderColor : offerableBorderColor);
        }

        RefreshRitual();
        UpdateCollectButton();
    }

    void ClearSelection(){
        selectedOffer = null;
        for(int i = 0; i < spawnedOffers.Count; i++){
            if(spawnedOffers[i] != null)
                spawnedOffers[i].SetBorderColor(offerableBorderColor);
        }
        RefreshRitual();
    }

    public void OnOfferClicked(ItemSlotUI slot){
        if(slot == null || slot.ItemData == null) return;
        if(ShrineManager.Instance == null) return;
        if(ShrineManager.Instance.isRitualActive) return;

        SelectOffer(slot);
    }
    #endregion

    #region RITUAL DISPLAY
    void RefreshRitual(){
        ShrineManager sm = ShrineManager.Instance;

        if(sm != null && sm.isRitualActive){
            ShrineRitual r = sm.currentRitual;
            if(r == null){
                ClearRitualDisplay();
                return;
            }

            ItemData ritualEgg = InventoryManager.Instance != null
                ? InventoryManager.Instance.GetItemData(r.itemName)
                : null;

            string status = r.isReady
                ? "Ready to collect"
                : $"Time remaining: {Mathf.CeilToInt(r.remainingTime)}s";

            ApplyRitualDisplay(ritualEgg, status);
            return;
        }

        if(selectedOffer != null && selectedOffer.ItemData != null){
            ApplyRitualDisplay(selectedOffer.ItemData, "Awaiting purification");
            return;
        }

        ClearRitualDisplay();
    }

    void ApplyRitualDisplay(ItemData egg, string statusText){
        if(egg == null){
            ClearRitualDisplay();
            return;
        }

        if(eggIconBlock != null && egg.itemIcon != null)
            eggIconBlock.SetImage(egg.itemIcon);

        if(eggNameText != null)
            eggNameText.Text = egg.itemName;

        RefreshLootSlots(egg.eggDropPool);

        if(ritualTimeText != null)
            ritualTimeText.Text = statusText;
    }

    void ClearRitualDisplay(){
        if(eggNameText != null) eggNameText.Text = "";
        if(ritualTimeText != null) ritualTimeText.Text = "";

        ClearLootSlots();
    }

    void RefreshLootSlots(WeightedLootTable pool){
        ClearLootSlots();

        if(pool == null) return;
        if(pool.entries == null || pool.entries.Count == 0) return;
        if(ritualLootParent == null) return;
        if(cachedSlotPrefab == null) return;

        int total = 0;
        foreach(WeightedLootTable.Entry e in pool.entries) total += e.weight;

        foreach(WeightedLootTable.Entry e in pool.entries){
            if(e.item == null) continue;

            float pct = total > 0 ? (e.weight / (float)total) * 100f : 0f;
            SpawnLootSlot(e.item, pct);
        }
    }

    void SpawnLootSlot(ItemData item, float percent){
        GameObject slot = Instantiate(cachedSlotPrefab, ritualLootParent);
        ItemSlotUI slotUI = slot.GetComponent<ItemSlotUI>();
        if(slotUI == null){
            Destroy(slot);
            return;
        }

        slotUI.Setup(item, null, SlotType.Inventory);
        slotUI.SetInteractable(false);

        if(slotUI.BaseArea != null)
            slotUI.BaseArea.Size.X.Value = lootSlotWidth;

        if(slotUI.QtyTextBlock != null)
            slotUI.QtyTextBlock.Text = $"<size={lootTextSize}>{percent:F0}%</size>";

        spawnedLootSlots.Add(slotUI);
    }

    void ClearLootSlots(){
        foreach(ItemSlotUI slot in spawnedLootSlots)
            if(slot != null) Destroy(slot.gameObject);
        spawnedLootSlots.Clear();
    }
    #endregion

    #region COLLECT BUTTON
    void UpdateCollectButton(){
        if(collectButton == null) return;

        ShrineManager sm = ShrineManager.Instance;

        if(sm == null || !sm.isRitualActive){
            bool hasSelection = selectedOffer != null && selectedOffer.ItemData != null;
            collectButton.Text = "Purify";
            collectButton.SetInteractable(hasSelection);
            return;
        }

        ShrineRitual r = sm.currentRitual;
        if(r == null){
            collectButton.Text = "Purifying...";
            collectButton.SetInteractable(false);
            return;
        }

        if(r.isReady){
            collectButton.Text = "Hatch";
            collectButton.SetInteractable(true);
        }
        else{
            collectButton.Text = "Purifying...";
            collectButton.SetInteractable(false);
        }
    }

    void OnCollectClicked(){
        if(ShrineManager.Instance == null) return;

        ShrineManager sm = ShrineManager.Instance;

        if(sm.isRitualActive){
            ShrineRitual r = sm.currentRitual;
            if(r != null && r.isReady) sm.Collect();
            return;
        }

        if(selectedOffer == null || selectedOffer.ItemData == null) return;
        if(!sm.CanOffer(selectedOffer.ItemData)) return;

        sm.StartRitual(selectedOffer.ItemData);
    }
    #endregion

    [Button("Refresh", EButtonEnableMode.Playmode)]
    public void DebugRefresh(){
        RefreshOffers();
        AutoSelectAfterChange();
        RefreshRitual();
        UpdateCollectButton();
        lastSecondsCache = -1;
        lastReadyState = false;
    }
}