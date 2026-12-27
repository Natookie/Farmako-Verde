using UnityEngine;
using System.Collections;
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
    [SerializeField] private GameObject eggPreview;
    [SerializeField] private PanelItem eggPreviewItem;
    [SerializeField] private UIBlock2D eggPreviewBlock;
    [SerializeField] private TextBlock eggNameText;
    [SerializeField] private TextBlock expectedDurationText;
    [SerializeField] private TextBlock remainingDurationText;
    [SerializeField] private TextBlock ritualTimeText;
    [SerializeField] private SlotRowList lootRowList;
    [SerializeField] private CoreButton collectButton;

    [Header("COLLECT BUTTON SPRITES")]
    [SerializeField] private Sprite purifySprite;
    [SerializeField] private Sprite hatchSprite;

    [Header("GACHA")]
    [SerializeField] private GameObject petPreview;
    [SerializeField] private PanelItem petPreviewItem;
    [SerializeField] private UIBlock petPreviewContent;
    [SerializeField] private UIBlock2D[] petPreviewWrappers;
    [SerializeField] private Vector2Int stopOffsetRange = new Vector2Int(1, 3);
    [SerializeField] private float scrollDuration = 2.6f;
    [SerializeField] private float easeSplit = 0.7f;
    [SerializeField] private float easeTailDistance = 0.1f;
    [SerializeField] private float hatchBeatDelay = 0.15f;
    [SerializeField] private float winnerHoldDelay = 1f;

    [Header("LOOT SLOT")]
    [SerializeField] private float lootSlotWidth = 100f;
    [SerializeField] private float lootTextSize = 200f;

    [Header("DEBUG")]
    [ReadOnly] public int offerableCount;
    [ReadOnly] public int lastDisplayedSeconds;
    [ReadOnly] public bool isSpinning;

    private UIBlock2D[] petPreviewBlocks;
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

        InitializePetIcons();
        HideAllPreviewBlocks();
        ShowEggPreviewOnly(snap: true);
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
            if(isSpinning) ForceEndSpin();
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

            if(ritualActive2 || isSpinning){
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
        if(isSpinning) return;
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
        if(isSpinning) return;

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
        if(isSpinning) return;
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

            ApplyRitualDisplay(ritualEgg, r);
            return;
        }

        if(selectedOffer != null && selectedOffer.ItemData != null){
            ApplyRitualDisplay(selectedOffer.ItemData, null);
            return;
        }

        ClearRitualDisplay();
    }

    void ApplyRitualDisplay(ItemData egg, ShrineRitual ritual){
        if(egg == null){
            ClearRitualDisplay();
            return;
        }

        if(eggPreviewBlock != null && egg.itemIcon != null) eggPreviewBlock.SetImage(egg.itemIcon);
        if(eggNameText != null) eggNameText.Text = egg.itemName;
        if(expectedDurationText != null) expectedDurationText.Text = FormatDuration((int)egg.ritualDuration);
        if(remainingDurationText != null){
            if(ritual != null && !ritual.isReady) remainingDurationText.Text = FormatDuration(Mathf.CeilToInt(ritual.remainingTime));
            else remainingDurationText.Text = FormatDuration(0);
        }

        if(ritualTimeText != null)
            ritualTimeText.Text = ritual != null
                ? (ritual.isReady ? "Ready to collect" : $"Time remaining: {Mathf.CeilToInt(ritual.remainingTime)}s")
                : "Awaiting purification";

        RefreshLootSlots(egg.eggDropPool);

        if(!isSpinning) ShowEggPreviewOnly(snap: false);
    }

    void ClearRitualDisplay(){
        if(eggPreviewBlock != null) eggPreviewBlock.SetImage((Texture2D)null);
        if(eggNameText != null) eggNameText.Text = "";
        if(expectedDurationText != null) expectedDurationText.Text = FormatDuration(0);
        if(remainingDurationText != null) remainingDurationText.Text = FormatDuration(0);
        if(ritualTimeText != null) ritualTimeText.Text = "";

        if(lootRowList != null) lootRowList.Clear();

        if(!isSpinning) ShowEggPreviewOnly(snap: false);
    }

    void ShowEggPreviewOnly(bool snap){
        if(petPreview != null && petPreview.activeSelf) petPreview.SetActive(false);

        if(eggPreview != null && !eggPreview.activeSelf){
            eggPreview.SetActive(true);
            if(snap && eggPreviewItem != null) eggPreviewItem.SnapToTarget();
        }
        else if(snap && eggPreviewItem != null) eggPreviewItem.SnapToTarget();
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
            slot.SetCountVisibility(CountVisibility.Always);

            if(slot.BaseArea != null) slot.BaseArea.Size.X.Value = lootSlotWidth;
            if(slot.QtyTextBlock != null) slot.QtyTextBlock.Text = $"<size={lootTextSize}>{pct:F0}%</size>";
        });
    }

    string FormatDuration(int totalSeconds){
        if(totalSeconds < 0) totalSeconds = 0;
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        return $"{minutes:00}:{seconds:00}";
    }
    #endregion

    #region COLLECT BUTTON
    void UpdateCollectButton(){
        if(collectButton == null) return;

        ShrineManager sm = ShrineManager.Instance;

        if(sm == null || !sm.isRitualActive){
            bool hasSelection = selectedOffer != null && selectedOffer.ItemData != null;
            collectButton.Text = "Purify";
            collectButton.SetIcon(purifySprite);
            collectButton.SetInteractable(hasSelection && !isSpinning);
            return;
        }

        ShrineRitual r = sm.currentRitual;
        if(r == null){
            collectButton.Text = "Purifying...";
            collectButton.SetIcon(purifySprite);
            collectButton.SetInteractable(false);
            return;
        }

        if(r.isReady){
            collectButton.Text = "Hatch";
            collectButton.SetIcon(hatchSprite);
            collectButton.SetInteractable(!isSpinning);
        }
        else{
            collectButton.Text = "Purifying...";
            collectButton.SetIcon(purifySprite);
            collectButton.SetInteractable(false);
        }
    }

    void OnCollectClicked(){
        if(ShrineManager.Instance == null) return;
        if(isSpinning) return;

        ShrineManager sm = ShrineManager.Instance;

        if(sm.isRitualActive){
            ShrineRitual r = sm.currentRitual;
            if(r != null && r.isReady) BeginHatchSequence();
            return;
        }

        if(selectedOffer == null || selectedOffer.ItemData == null) return;
        if(!sm.CanOffer(selectedOffer.ItemData)) return;

        sm.StartRitual(selectedOffer.ItemData);
    }
    #endregion

    #region GACHA
    [Button("INITIALIZE PET ICONS")]
    public void InitializePetIcons(){
        if(petPreviewWrappers == null || petPreviewWrappers.Length == 0){
            petPreviewBlocks = null;
            return;
        }

        petPreviewBlocks = new UIBlock2D[petPreviewWrappers.Length];

        for(int i = 0; i < petPreviewWrappers.Length; i++){
            UIBlock2D wrapper = petPreviewWrappers[i];
            if(wrapper == null) continue;

            UIBlock2D[] found = wrapper.GetComponentsInChildren<UIBlock2D>(true);
            UIBlock2D icon = null;
            for(int f = 0; f < found.Length; f++){
                if(found[f] != wrapper){ icon = found[f]; break; }
            }

            petPreviewBlocks[i] = icon;
        }
    }

    void BeginHatchSequence(){
        if(petPreviewBlocks == null || petPreviewBlocks.Length < 2) InitializePetIcons();

        if(petPreviewContent == null || petPreviewBlocks == null || petPreviewBlocks.Length < 2){
            Debug.LogWarning("ShrineUI: gacha references not assigned or not enough preview blocks.");
            if(ShrineManager.Instance != null)
                ShrineManager.Instance.Collect(ShrineManager.Instance.RollWinner());
            return;
        }

        ItemData winner = ShrineManager.Instance.RollWinner();
        if(winner == null){
            Debug.LogWarning("ShrineUI: winner roll returned null.");
            return;
        }

        int blockCount = petPreviewBlocks.Length;
        int offset = Mathf.Clamp(Random.Range(stopOffsetRange.x, stopOffsetRange.y + 1), 0, blockCount - 1);
        int winnerIndex = blockCount - 1 - offset;
        if(winnerIndex < 0) winnerIndex = 0;

        FillPreviewBlocks(winner, winnerIndex);

        isSpinning = true;
        UpdateCollectButton();

        StartCoroutine(HatchSequence(winner, winnerIndex));
    }

    IEnumerator HatchSequence(ItemData winner, int winnerIndex){
        float eggOutTime = eggPreviewItem != null ? eggPreviewItem.ExitDuration : 0f;

        if(eggPreviewItem != null) eggPreviewItem.AnimateToOriginal();
        if(eggOutTime > 0f) yield return new WaitForSecondsRealtime(eggOutTime);
        if(eggPreview != null) eggPreview.SetActive(false);

        if(hatchBeatDelay > 0f) yield return new WaitForSecondsRealtime(hatchBeatDelay);

        if(petPreview != null) petPreview.SetActive(true);

        float petInTime = petPreviewItem != null ? petPreviewItem.AnimDuration : 0f;
        if(petPreviewItem != null) petPreviewItem.AnimateToTarget();
        if(petInTime > 0f) yield return new WaitForSecondsRealtime(petInTime);

        float cellWidth = ResolveCellWidth();
        float startX = 0f;
        float targetX = -(winnerIndex * cellWidth);

        petPreviewContent.Position.X.Value = startX;

        yield return SpinRoutine(startX, targetX);

        if(ShrineManager.Instance != null)
            ShrineManager.Instance.Collect(winner);

        if(winnerHoldDelay > 0f) yield return new WaitForSecondsRealtime(winnerHoldDelay);

        float petOutTime = petPreviewItem != null ? petPreviewItem.ExitDuration : 0f;
        if(petPreviewItem != null) petPreviewItem.AnimateToOriginal();
        if(petOutTime > 0f) yield return new WaitForSecondsRealtime(petOutTime);
        if(petPreview != null) petPreview.SetActive(false);

        isSpinning = false;

        if(eggPreview != null) eggPreview.SetActive(true);
        if(eggPreviewItem != null) eggPreviewItem.AnimateToTarget();

        RefreshOffers();
        AutoSelectAfterChange();
        RefreshRitual();
        UpdateCollectButton();
    }

    void FillPreviewBlocks(ItemData winner, int winnerIndex){
        WeightedLootTable pool = ResolvePool();

        for(int i = 0; i < petPreviewBlocks.Length; i++){
            UIBlock2D block = petPreviewBlocks[i];
            if(block == null) continue;

            ItemData item;
            if(i == winnerIndex) item = winner;
            else item = RollFiller(pool);

            if(item != null && item.itemIcon != null) block.SetImage(item.itemIcon);
            else block.SetImage((Texture2D)null);
        }
    }

    WeightedLootTable ResolvePool(){
        ShrineManager sm = ShrineManager.Instance;
        if(sm == null || sm.currentRitual == null) return null;

        ItemData egg = InventoryManager.Instance != null
            ? InventoryManager.Instance.GetItemData(sm.currentRitual.itemName)
            : null;

        return egg != null ? egg.eggDropPool : null;
    }

    ItemData RollFiller(WeightedLootTable pool){
        if(pool == null) return null;
        return pool.Roll();
    }

    float ResolveCellWidth(){
        if(petPreviewWrappers != null && petPreviewWrappers.Length > 1 && petPreviewWrappers[0] != null && petPreviewWrappers[1] != null){
            petPreviewContent.CalculateLayout();
            float pitch = petPreviewWrappers[1].Position.XY.Value.x - petPreviewWrappers[0].Position.XY.Value.x;
            if(pitch > 0f && !float.IsNaN(pitch)) return pitch;
        }

        if(petPreviewWrappers != null && petPreviewWrappers.Length > 0 && petPreviewWrappers[0] != null){
            petPreviewWrappers[0].CalculateLayout();
            float w = petPreviewWrappers[0].CalculatedSize.X.Value;
            if(w > 0f && !float.IsNaN(w)) return w;
        }

        if(eggPreviewBlock != null){
            eggPreviewBlock.CalculateLayout();
            float w = eggPreviewBlock.CalculatedSize.X.Value;
            if(w > 0f && !float.IsNaN(w)) return w;
        }

        return 200f;
    }

    IEnumerator SpinRoutine(float startX, float targetX){
        float elapsed = 0f;
        float duration = Mathf.Max(0.1f, scrollDuration);
        if(petPreviewItem != null) petPreviewItem.CancelAnimations(snapToTarget: true);
        petPreviewContent.Position.X.Value = startX;

        while(elapsed < duration){
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float eased = EaseTwoPhase(t, easeSplit, easeTailDistance);
            float x = Mathf.LerpUnclamped(startX, targetX, eased);
            petPreviewContent.Position.X.Value = x;

            yield return null;
        }

        petPreviewContent.Position.X.Value = targetX;
    }

    void ForceEndSpin(){
        StopAllCoroutines();

        if(ShrineManager.Instance != null && ShrineManager.Instance.isRitualActive)
            ShrineManager.Instance.Collect(ShrineManager.Instance.RollWinner());

        isSpinning = false;

        if(petPreview != null && petPreview.activeSelf) petPreview.SetActive(false);
        if(eggPreview != null && !eggPreview.activeSelf) eggPreview.SetActive(true);
        if(eggPreviewItem != null) eggPreviewItem.SnapToTarget();

        if(petPreviewItem != null) petPreviewItem.CancelAnimations(snapToTarget: false);
        if(eggPreviewItem != null) eggPreviewItem.CancelAnimations(snapToTarget: true);

        UpdateCollectButton();
    }

    void HideAllPreviewBlocks(){
        if(petPreviewBlocks == null) return;
        for(int i = 0; i < petPreviewBlocks.Length; i++)
            if(petPreviewBlocks[i] != null) petPreviewBlocks[i].SetImage((Texture2D)null);
    }

    static float EaseTwoPhase(float t, float split, float tailDistance){
        split = Mathf.Clamp(split, 0.05f, 0.95f);
        tailDistance = Mathf.Clamp(tailDistance, 0.01f, 0.5f);

        if(t <= split) return (t / split) * (1f - tailDistance);

        float u = (t - split) / (1f - split);
        return (1f - tailDistance) + (1f - Mathf.Pow(1f - u, 2f)) * tailDistance;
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