using UnityEngine;
using System.Collections.Generic;
using Nova;
using NaughtyAttributes;

public class ShrineUI : MonoBehaviour
{
    public static ShrineUI Instance { get; private set; }

    [Header("OFFER LIST")]
    [SerializeField] private SlotRowList offerRowList;
    [SerializeField] private Color offerableBorderColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private Color selectedBorderColor = new Color(0.4f, 0.9f, 0.4f);
    [SerializeField] private Color ritualBorderColor = new Color(0.5f, 0.5f, 0.5f);

    [Header("RITUAL DISPLAY")]
    [SerializeField] private UIBlock2D eggIconBlock;
    [SerializeField] private TextBlock eggNameText;
    [SerializeField] private TextBlock ritualTimeText;
    [SerializeField] private SlotRowList lootRowList;
    [SerializeField] private CoreButton collectButton;

    [Header("LOOT SLOT")]
    [SerializeField] private float lootSlotWidth = 100f;
    [SerializeField] private float lootTextSize = 200f;

    [Header("DEBUG")]
    [ReadOnly] public int offerableCount;
    [ReadOnly] public int lastDisplayedSeconds;

    private ItemSlotUI selectedOffer;
    private bool isPanelOpen;
    private int lastSecondsCache = -1;
    private bool lastReadyState;

    private struct OfferEntry{
        public ItemData item;
        public InventorySaveData data;
        public bool isRitualEgg;
    }

    private readonly List<OfferEntry> offerEntries = new List<OfferEntry>();
    private readonly List<WeightedLootTable.Entry> lootEntries = new List<WeightedLootTable.Entry>();
    private float lootTotalWeight;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Start(){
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
        if(offerRowList == null) return;

        offerEntries.Clear();

        if(InventoryManager.Instance == null){
            offerRowList.Clear();
            offerableCount = 0;
            return;
        }

        ShrineManager sm = ShrineManager.Instance;
        bool ritualActive = sm != null && sm.isRitualActive;
        ShrineRitual ritual = ritualActive ? sm.currentRitual : null;
        string ritualEggName = ritual != null ? ritual.itemName : null;

        List<InventorySaveData> items = InventoryManager.Instance.GetItemsByCategory(ItemCategory.Eggs);
        offerableCount = items != null ? items.Count : 0;

        if(ritualActive && !string.IsNullOrEmpty(ritualEggName)){
            bool inInventory = false;

            if(items != null){
                for(int i = 0; i < items.Count; i++){
                    if(items[i].itemName == ritualEggName){ inInventory = true; break; }
                }
            }

            if(!inInventory){
                ItemData ritualEgg = InventoryManager.Instance.GetItemData(ritualEggName);
                if(ritualEgg != null)
                    offerEntries.Add(new OfferEntry{ item = ritualEgg, data = null, isRitualEgg = true });
            }
        }

        if(items != null){
            for(int i = 0; i < items.Count; i++){
                InventorySaveData data = items[i];
                ItemData item = InventoryManager.Instance.GetItemData(data.itemName);
                if(item == null) continue;

                bool isRitualEgg = ritualActive && data.itemName == ritualEggName;
                offerEntries.Add(new OfferEntry{ item = item, data = data, isRitualEgg = isRitualEgg });
            }
        }

        offerRowList.SetItems(offerEntries.Count, (slot, i) => {
            OfferEntry entry = offerEntries[i];
            slot.Setup(entry.item, entry.data, SlotType.ShrineOffer);
            slot.SetSlotIndex(i);

            ShrineManager sm2 = ShrineManager.Instance;
            bool ritualActive2 = sm2 != null && sm2.isRitualActive;

            if(ritualActive2){
                slot.SetInteractable(false);
                slot.SetBorderColor(ritualBorderColor);
            }
            else{
                slot.SetInteractable(true);
                slot.SetBorderColor(offerableBorderColor);
            }
        });

        selectedOffer = null;
    }

    void AutoSelectOnOpen(){
        ShrineManager sm = ShrineManager.Instance;
        if(sm != null && sm.isRitualActive) return;
        if(offerRowList == null || offerRowList.Slots.Count == 0) return;
        SelectOffer(offerRowList.Slots[0]);
    }

    void AutoSelectAfterChange(){
        ShrineManager sm = ShrineManager.Instance;

        if(sm != null && sm.isRitualActive){
            selectedOffer = null;
            return;
        }

        if(offerRowList == null || offerRowList.Slots.Count == 0){
            selectedOffer = null;
            return;
        }

        if(selectedOffer != null && ContainsSlot(selectedOffer)){
            SelectOffer(selectedOffer);
            return;
        }

        SelectOffer(offerRowList.Slots[0]);
    }

    bool ContainsSlot(ItemSlotUI slot){
        if(offerRowList == null) return false;
        IReadOnlyList<ItemSlotUI> slots = offerRowList.Slots;
        for(int i = 0; i < slots.Count; i++)
            if(slots[i] == slot) return true;
        return false;
    }

    void SelectOffer(ItemSlotUI slot){
        ShrineManager sm = ShrineManager.Instance;
        if(sm != null && sm.isRitualActive) return;

        selectedOffer = slot;

        if(offerRowList != null){
            IReadOnlyList<ItemSlotUI> slots = offerRowList.Slots;
            for(int i = 0; i < slots.Count; i++){
                ItemSlotUI s = slots[i];
                if(s == null) continue;
                s.SetBorderColor(s == selectedOffer ? selectedBorderColor : offerableBorderColor);
            }
        }

        RefreshRitual();
        UpdateCollectButton();
    }

    void ClearSelection(){
        selectedOffer = null;

        if(offerRowList != null){
            IReadOnlyList<ItemSlotUI> slots = offerRowList.Slots;
            for(int i = 0; i < slots.Count; i++){
                if(slots[i] != null)
                    slots[i].SetBorderColor(offerableBorderColor);
            }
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

        if(lootRowList != null) lootRowList.Clear();
    }

    void RefreshLootSlots(WeightedLootTable pool){
        if(lootRowList == null) return;

        lootEntries.Clear();
        lootTotalWeight = 0f;

        if(pool == null || pool.entries == null || pool.entries.Count == 0){
            lootRowList.Clear();
            return;
        }

        for(int i = 0; i < pool.entries.Count; i++){
            WeightedLootTable.Entry e = pool.entries[i];
            if(e.item == null) continue;
            lootEntries.Add(e);
            lootTotalWeight += e.weight;
        }

        lootRowList.SetItems(lootEntries.Count, (slot, i) => {
            WeightedLootTable.Entry e = lootEntries[i];
            float pct = lootTotalWeight > 0f ? (e.weight / lootTotalWeight) * 100f : 0f;

            slot.Setup(e.item, null, SlotType.Inventory);
            slot.SetInteractable(false);

            if(slot.BaseArea != null)
                slot.BaseArea.Size.X.Value = lootSlotWidth;

            if(slot.QtyTextBlock != null)
                slot.QtyTextBlock.Text = $"<size={lootTextSize}>{pct:F0}%</size>";
        });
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