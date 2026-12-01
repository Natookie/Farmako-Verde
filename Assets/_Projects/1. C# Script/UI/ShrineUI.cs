using UnityEngine;
using System.Text;
using System.Collections.Generic;
using Nova;
using NaughtyAttributes;

public class ShrineUI : MonoBehaviour
{
    public static ShrineUI Instance { get; private set; }

    [Header("OFFER LIST")]
    [SerializeField] private Transform offerListParent;
    [SerializeField] private Color offerableBorderColor = new Color(0.3f, 1f, 0.3f);

    [Header("RITUAL DISPLAY")]
    [SerializeField] private GameObject ritualPanel;
    [SerializeField] private ItemView ritualItemView;
    [SerializeField] private TextBlock ritualTimeText;
    [SerializeField] private TextBlock ritualLootText;
    [SerializeField] private CoreButton collectButton;
    [SerializeField] private Color collectEnabledColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private Color collectDisabledColor = new Color(0.5f, 0.5f, 0.5f);

    [Header("DEBUG")]
    [ReadOnly] public int offerableCount;
    [ReadOnly] public int lastDisplayedSeconds;

    private GameObject cachedSlotPrefab;
    private List<ItemSlotUI> spawnedOffers = new List<ItemSlotUI>();
    private bool isPanelOpen;
    private int lastSecondsCache = -1;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        if(ritualPanel != null) ritualPanel.SetActive(false);
    }

    void Start(){
        if(GameAssets.Instance != null) cachedSlotPrefab = GameAssets.Instance.itemSlotPrefab;
        if(cachedSlotPrefab == null) Debug.LogError("GameAssets.itemSlotPrefab is not assigned!");

        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled += HandlePanelToggled;
        if(ShrineManager.Instance != null) ShrineManager.Instance.OnShrineChanged += RefreshRitual;
        if(InventoryManager.Instance != null) InventoryManager.Instance.OnInventoryChanged += RefreshOffers;

        if(collectButton != null) collectButton.OnClick.AddListener(OnCollectClicked);
    }

    void OnDestroy(){
        if(PanelManager.Instance != null)
            PanelManager.Instance.OnPanelToggled -= HandlePanelToggled;
        if(ShrineManager.Instance != null)
            ShrineManager.Instance.OnShrineChanged -= RefreshRitual;
        if(InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged -= RefreshOffers;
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
            return;
        }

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
            RefreshOffers();
            RefreshRitual();
        }
    }

    #region OFFER LIST
    void RefreshOffers(){
        if(offerListParent == null) return;
        ClearOffers();

        if(InventoryManager.Instance == null) return;

        List<InventorySaveData> items = InventoryManager.Instance.GetItemsByCategory(ItemCategory.Eggs);
        offerableCount = items.Count;

        if(cachedSlotPrefab == null) return;

        foreach(InventorySaveData data in items){
            ItemData item = InventoryManager.Instance.GetItemData(data.itemName);
            if(item == null) continue;

            GameObject slot = Instantiate(cachedSlotPrefab, offerListParent);
            ItemSlotUI slotUI = slot.GetComponent<ItemSlotUI>();
            if(slotUI == null) continue;

            slotUI.Setup(item, data, SlotType.ShrineOffer);
            slotUI.SetBorderColor(offerableBorderColor);
            spawnedOffers.Add(slotUI);
        }
    }

    void ClearOffers(){
        foreach(ItemSlotUI slot in spawnedOffers)
            if(slot != null) Destroy(slot.gameObject);
        spawnedOffers.Clear();
    }
    #endregion

    #region RITUAL DISPLAY
    void RefreshRitual(){
        if(ritualPanel == null) return;

        if(ShrineManager.Instance == null || !ShrineManager.Instance.isRitualActive){
            ritualPanel.SetActive(false);
            lastSecondsCache = -1;
            return;
        }

        ritualPanel.SetActive(true);
        ShrineRitual r = ShrineManager.Instance.currentRitual;
        ItemData egg = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemData(r.itemName) : null;

        if(egg != null && ritualItemView != null){
            SlotItemView view = ritualItemView.Visuals as SlotItemView;
            if(view != null){
                view.itemNameText.Text = egg.itemName;
                view.itemIcon.SetImage(egg.itemIcon);
            }
        }

        if(ritualLootText != null)
            ritualLootText.Text = egg != null ? BuildLootPreview(egg.eggDropPool) : "";
    }

    string BuildLootPreview(WeightedLootTable pool){
        if(pool == null) return "(no drop pool)";
        if(pool.entries == null || pool.entries.Count == 0) return "(empty pool)";

        StringBuilder sb = new StringBuilder();
        int total = 0;
        foreach(WeightedLootTable.Entry e in pool.entries) total += e.weight;

        foreach(WeightedLootTable.Entry e in pool.entries){
            if(e.item == null) continue;
            if(sb.Length > 0) sb.Append('\n');

            float pct = total > 0 ? (e.weight / (float)total) * 100f : 0f;
            sb.Append($"{e.item.itemName} x{e.minAmount}");
            if(e.maxAmount > e.minAmount) sb.Append($"-{e.maxAmount}");
            sb.Append($" ({pct:F0}%)");
        }

        if(pool.maxCurrency > 0){
            if(sb.Length > 0) sb.Append('\n');
            sb.Append($"Currency: {pool.minCurrency}-{pool.maxCurrency}");
        }

        return sb.Length > 0 ? sb.ToString() : "(empty)";
    }

    public void OnOfferClicked(ItemSlotUI slot){
        if(slot == null || slot.ItemData == null) return;
        if(ShrineManager.Instance == null) return;
        if(!ShrineManager.Instance.CanOffer(slot.ItemData)) return;

        ShrineManager.Instance.StartRitual(slot.ItemData);
    }

    void OnCollectClicked(){
        if(ShrineManager.Instance == null) return;
        ShrineManager.Instance.Collect();
    }
    #endregion

    [Button("Refresh", EButtonEnableMode.Playmode)]
    public void DebugRefresh(){
        RefreshOffers();
        RefreshRitual();
        lastSecondsCache = -1;
    }
}