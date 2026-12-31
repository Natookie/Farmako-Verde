using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Collections;
using Nova;
using NaughtyAttributes;

public class InventoryUI : MonoBehaviour
{
    public static InventoryUI Instance { get; private set; }

    [Header("TWEAK")]
    [SerializeField] private Transform inventoryParent;
    [SerializeField] private SlotRowList rowList;
    [SerializeField] ItemDatabase itemDatabase;
    [SerializeField] private CoreSearchField searchField;
    [ReadOnly] public ItemCategory currentCategory = ItemCategory.All;

    [Header("HOTBAR")]
    [SerializeField] private Hotbar hotbar;
    [Space(10)]
    [SerializeField] private Color inUseBorderColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private Color defaultBorderColor = Color.cyan;

    [Header("ITEM DETAILS")]
    [SerializeField] private GameObject itemDetailPanel;
    [SerializeField] private GameObject characterDetailPanel;
    [SerializeField] private ItemStatsUI itemStatsUI;

    [Header("PANEL DETAILS")]
    [SerializeField] private TextBlock panelCategory;
    [SerializeField] private TextBlock panelCount;

    private InventoryManager IM;
    private ItemSlotUI selectedSlot;

    public Hotbar Hotbar => hotbar;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Start(){
        IM = InventoryManager.Instance;

        if(searchField != null) searchField.OnQueryChanged += HandleSearchChanged;
        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled += HandlePanelToggled;
        if(IM != null) IM.OnInventoryChanged += HandleInventoryChanged;

        ShowCharacterPanel();
        StartCoroutine(DelayedUpdate());
    }

    IEnumerator DelayedUpdate(){
        yield return new WaitForEndOfFrame();
        UpdateUI();
        if(hotbar != null) hotbar.UpdateHotbarUI();
    }

    void OnDestroy(){
        if(searchField != null) searchField.OnQueryChanged -= HandleSearchChanged;

        if(PanelManager.Instance != null)
            PanelManager.Instance.OnPanelToggled -= HandlePanelToggled;

        if(IM != null) IM.OnInventoryChanged -= HandleInventoryChanged;
    }

    void HandlePanelToggled(string panelName, bool isOpen){
        if(panelName == "Inventory" && isOpen)
            UpdateUI();

        if(!isOpen){
            if(InventoryDragManager.Instance != null) InventoryDragManager.Instance.ForceCancelFromPanelClose();
            ClearSelection();
        }
    }

    void HandleSearchChanged(string query){
        UpdateUI();
    }

    void HandleInventoryChanged(){
        if(hotbar != null) hotbar.UpdateHotbarUI();
        RefreshInUseBorders();

        if(PanelManager.Instance == null) return;
        if(PanelManager.Instance.currentPanelName != "Inventory") return;
        UpdateUI();
    }

    public void SetCategory(ItemCategory value){
        if(currentCategory == value) return;
        currentCategory = value;
        ClearSelection();
        UpdateUI();
    }

    public void UpdateUI(){
        if(IM == null){
            Debug.LogError("IM is null!");
            return;
        }

        if(rowList == null){
            Debug.LogError("InventoryUI: rowList is not assigned!");
            return;
        }

        ClearSelection();

        List<InventorySaveData> items = IM.GetItemsByCategory(currentCategory);
        List<InventorySaveData> valid = new List<InventorySaveData>(items.Count);

        for(int i = 0; i < items.Count; i++){
            InventorySaveData data = items[i];
            ItemData item = IM.GetItemData(data.itemName);
            if(item == null) continue;
            if(searchField != null && !searchField.Matches(item.itemName)) continue;
            valid.Add(data);
        }

        rowList.SetItems(valid.Count, (slot, i) => {
            InventorySaveData data = valid[i];
            ItemData item = IM.GetItemData(data.itemName);
            slot.Setup(item, data, SlotType.Inventory);
            slot.BaseArea.Border.Color = defaultBorderColor;
        });

        selectedSlot = null;
        RefreshInUseBorders();

        if(panelCategory != null) panelCategory.Text = currentCategory.ToString();
        if(panelCount != null) panelCount.Text = $"{rowList.Slots.Count} items";
    }

    #region SELECTION
    public bool IsSlotSelected(ItemSlotUI slot) => selectedSlot == slot;

    public void SelectSlot(ItemSlotUI slot){
        if(slot == null) return;
        if(slot.ItemData == null) return;

        selectedSlot = slot;

        if(itemStatsUI != null) itemStatsUI.RefreshVisual(slot.ItemData, slot.ItemData.statModifier);

        if(itemDetailPanel != null) itemDetailPanel.SetActive(true);
        if(characterDetailPanel != null) characterDetailPanel.SetActive(false);
    }

    public void ClearSelection(){
        selectedSlot = null;
        ShowCharacterPanel();
    }

    void ShowCharacterPanel(){
        if(itemDetailPanel != null) itemDetailPanel.SetActive(false);
        if(characterDetailPanel != null) characterDetailPanel.SetActive(true);
    }
    #endregion

    #region SLOT CLICK
    public void HandleInventorySlotClicked(ItemSlotUI slot){
        if(slot == null) return;

        if(InventoryDragManager.Instance != null && InventoryDragManager.Instance.HasGhost){
            InventoryDragManager.Instance.HandleSlotClicked(slot);
            return;
        }

        if(slot.IsHotbar){
            HandleHotbarSlotClicked(slot);
            return;
        }

        ItemData item = slot.ItemData;
        if(item == null) return;

        bool wasSelected = selectedSlot == slot;
        SelectSlot(slot);

        if(item.category == ItemCategory.Special){
            if(hotbar != null) hotbar.EquipPet(item);
            RefreshInUseBorders();
            return;
        }

        if(Keyboard.current != null && Keyboard.current.shiftKey.isPressed){
            if(hotbar != null && hotbar.CanGoInFlex(item)) TryAddToEmptyFlex(item);
            return;
        }

        if(wasSelected){
            if(InventoryDragManager.Instance != null) InventoryDragManager.Instance.HandleSlotClicked(slot);
            return;
        }

        if(item.toolType != ToolType.None){
            if(hotbar != null) hotbar.AssignToolFromItem(item);
            RefreshInUseBorders();
            return;
        }

        if(hotbar != null && hotbar.CanGoInFlex(item) && !hotbar.IsItemInFlex(item)){
            TryAddToEmptyFlex(item);
            return;
        }
    }

    void HandleHotbarSlotClicked(ItemSlotUI slot){
        if(slot == null) return;

        if(slot.IsToolHotbar){
            if(hotbar != null) hotbar.SelectTool(slot.SlotIndex);
            return;
        }

        if(slot.IsFlexHotbar){
            if(hotbar != null) hotbar.SelectFlex(slot.SlotIndex + 5);
            return;
        }

        if(slot.type == SlotType.PetHotbar){
            if(hotbar != null && hotbar.ActivePet != null) SelectSlot(slot);
        }
    }

    public bool TrySwapInventory(ItemSlotUI source, ItemSlotUI target){
        if(source == null || target == null) return false;
        if(source == target) return false;
        if(source.ItemData == null || target.ItemData == null) return false;
        if(IM == null) return false;

        return IM.SwapItems(source.ItemData.itemName, target.ItemData.itemName);
    }

    public int GetItemQuantity(string itemName){
        if(IM == null) return 0;
        return IM.GetItemQuantity(itemName);
    }
    #endregion

    #region HOTBAR FORWARDERS
    public void RemoveHotbarSlot(ItemSlotUI slot){
        if(hotbar != null) hotbar.RemoveSlot(slot);
        RefreshInUseBorders();
    }

    public bool AssignFlexFromGhost(int index, ItemData item){
        if(hotbar == null) return false;
        bool result = hotbar.AssignFlexFromGhost(index, item);
        if(result) RefreshInUseBorders();
        return result;
    }

    public bool TryAddToEmptyFlex(ItemData item){
        if(hotbar == null) return false;
        bool result = hotbar.TryAddToEmptyFlex(item);
        if(result) RefreshInUseBorders();
        return result;
    }

    public void SelectTool(int index){
        if(hotbar != null) hotbar.SelectTool(index);
        RefreshInUseBorders();
    }

    public void SelectFlex(int slot){
        if(hotbar != null) hotbar.SelectFlex(slot);
        RefreshInUseBorders();
    }

    public void CycleTool(int step){
        if(hotbar != null) hotbar.CycleTool(step);
        RefreshInUseBorders();
    }

    public void CycleFlex(int step){
        if(hotbar != null) hotbar.CycleFlex(step);
        RefreshInUseBorders();
    }

    public ItemData ActivePet => hotbar != null ? hotbar.ActivePet : null;
    public ItemData ActiveTool => GetActiveToolItem();
    public ItemData ActiveFlexible => GetActiveFlexItem();

    public ItemData GetActiveToolItem(){
        return hotbar != null ? hotbar.GetActiveToolItem() : null;
    }

    public ItemData GetActiveFlexItem(){
        return hotbar != null ? hotbar.GetActiveFlexItem() : null;
    }

    public ToolType activeToolType => hotbar != null ? hotbar.activeToolType : ToolType.None;
    public int activeFlexSlot => hotbar != null ? hotbar.activeFlexSlot : 0;
    public string activeToolName => hotbar != null ? hotbar.activeToolName : "(empty)";
    public string activeFlexName => hotbar != null ? hotbar.activeFlexName : "(empty)";
    public string activePetName => hotbar != null ? hotbar.activePetName : "(empty)";

    public void GetHotbarForSave(out List<string> tools, out List<string> flex, out string pet, out int toolIndex, out int flexIndex){
        if(hotbar != null){
            hotbar.GetHotbarForSave(out tools, out flex, out pet, out toolIndex, out flexIndex);
            return;
        }

        tools = new List<string>();
        flex = new List<string>();
        pet = "";
        toolIndex = 0;
        flexIndex = 0;
    }

    public void LoadHotbarFromSave(List<string> tools, List<string> flex, string pet, int toolIndex, int flexIndex){
        if(hotbar != null) hotbar.LoadHotbarFromSave(tools, flex, pet, toolIndex, flexIndex);
        RefreshInUseBorders();
    }
    #endregion

    void RefreshInUseBorders(){
        if(rowList == null) return;

        IReadOnlyList<ItemSlotUI> slots = rowList.Slots;
        for(int i = 0; i < slots.Count; i++){
            ItemSlotUI slot = slots[i];
            if(slot == null || slot.ItemData == null) continue;
            bool inUse = hotbar != null && hotbar.IsItemInUse(slot.ItemData);
            slot.BaseArea.Border.Color = inUse ? inUseBorderColor : defaultBorderColor;
        }
    }
}