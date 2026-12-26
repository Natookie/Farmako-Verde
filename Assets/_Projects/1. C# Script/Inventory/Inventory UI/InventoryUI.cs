using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using System.Collections;
using Nova;
using NaughtyAttributes;

public class InventoryUI : MonoBehaviour
{
    public static InventoryUI Instance {get; private set;}

    [Header("TWEAK")]
    [SerializeField] private Transform inventoryParent;
    [SerializeField] private SlotRowList rowList;
    [SerializeField] ItemDatabase itemDatabase;
    [ReadOnly] public ItemCategory currentCategory = ItemCategory.All;

    [Header("HOTBAR")]
    [SerializeField] private ItemSlotUI[] toolsBar = new ItemSlotUI[4];
    [SerializeField] private ItemSlotUI[] flexBar = new ItemSlotUI[6];
    [SerializeField] private ItemSlotUI petHotBar;
    [Space(10)]
    [SerializeField] private Color selectedBorderColor = Color.green;
    [SerializeField] private Color inUseBorderColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private Color petEquippedBorderColor = new Color(0.9f, 0.8f, 0.3f);
    [Space(10)]
    [ReadOnly] public ToolType activeToolType;
    [ReadOnly] public int activeFlexSlot;
    [ReadOnly] public string activeToolName;
    [ReadOnly] public string activeFlexName;
    [ReadOnly] public string activePetName;

    [Header("ITEM DETAILS")]
    [SerializeField] private GameObject itemDetailPanel;
    [SerializeField] private GameObject characterDetailPanel;
    [SerializeField] private ItemStatsUI itemStatsUI;

    [Header("PANEL DETAILS")]
    [SerializeField] private TextBlock panelCategory;
    [SerializeField] private TextBlock panelCount;

    [Header("HOTBAR DEFAULTS [DEBUG]")]
    [SerializeField] private ItemData staff;
    [SerializeField] private ItemData pickaxe;
    [SerializeField] private ItemData hoe;
    [SerializeField] private ItemData wateringCan;
    [Space(10)]
    [SerializeField] private ItemData wheatSeed;
    [Space(10)]
    [SerializeField] private ItemData dog;

    private static readonly ToolType[] toolSlots = {
        ToolType.Staff,
        ToolType.Pickaxe,
        ToolType.Hoe,
        ToolType.WateringCan,
    };
    private static readonly int[] flexKeys = {5, 6, 7, 8, 9, 10};

    private Color[] toolsOriginalBorder;
    private Color[] flexOriginalBorder;
    private Color petOriginalBorder;

    private ItemData[] toolHotbar = new ItemData[4];
    private ItemData[] flexHotbar = new ItemData[6];
    private ItemData activePet;

    private InventoryManager IM;
    private ItemSlotUI selectedSlot;

    private bool hasRenderedOnce;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        activeToolType = ToolType.Staff;
        activeFlexSlot = 5;

        CacheOriginalBorders();
    }

    void Start(){
        IM = InventoryManager.Instance;

        toolHotbar[0] = staff;
        toolHotbar[1] = pickaxe;
        toolHotbar[2] = hoe;
        toolHotbar[3] = wateringCan;
        flexHotbar[0] = wheatSeed;

        activePet = dog;
        activePetName = activePet != null ? activePet.itemName : "(empty)";

        AssignHotbarSlotIndices();

        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled += HandlePanelToggled;
        if(IM != null) IM.OnInventoryChanged += HandleInventoryChanged;
        if(activePet != null && PlayerStatsProvider.Instance != null)
            PlayerStatsProvider.Instance.SetPetModifier(activePet.statModifier, activePet.itemName);

        ShowCharacterPanel();
        StartCoroutine(DelayedUpdate());
    }

    void AssignHotbarSlotIndices(){
        for(int i = 0; i < toolsBar.Length; i++)
            if(toolsBar[i] != null) toolsBar[i].SetSlotIndex(i);

        for(int i = 0; i < flexBar.Length; i++)
            if(flexBar[i] != null) flexBar[i].SetSlotIndex(i);

        if(petHotBar != null) petHotBar.SetSlotIndex(0);
    }

    IEnumerator DelayedUpdate(){
        yield return new WaitForEndOfFrame();
        UpdateUI();
        RefreshActiveItems();
        UpdateHotbarUI();
        hasRenderedOnce = true;
    }

    public void RemoveHotbarSlot(ItemSlotUI slot){
        if(slot == null) return;

        if(slot.IsToolHotbar){
            int idx = slot.SlotIndex;
            if(idx >= 0 && idx < toolHotbar.Length) toolHotbar[idx] = null;
        }
        else if(slot.IsFlexHotbar){
            int idx = slot.SlotIndex;
            if(idx >= 0 && idx < flexHotbar.Length) flexHotbar[idx] = null;
        }
        else if(slot.type == SlotType.PetHotbar){
            activePet = null;
            activePetName = "(empty)";
        }

        RefreshActiveItems();
        UpdateHotbarUI();
        RefreshInUseBorders();
    }

    void OnDestroy(){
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

    void HandleInventoryChanged(){
        if(hasRenderedOnce) PruneEmptyFlexEntries();
        UpdateHotbarUI();
        RefreshInUseBorders();

        if(PanelManager.Instance == null) return;
        if(PanelManager.Instance.currentPanelName != "Inventory") return;
        UpdateUI();
    }

    void PruneEmptyFlexEntries(){
        if(IM == null) return;

        bool changed = false;
        for(int i = 0; i < flexHotbar.Length; i++){
            ItemData item = flexHotbar[i];
            if(item == null) continue;
            if(IM.GetItemQuantity(item.itemName) > 0) continue;

            flexHotbar[i] = null;
            changed = true;
        }

        if(changed) RefreshActiveItems();
    }

    void CacheOriginalBorders(){
        toolsOriginalBorder = new Color[toolsBar.Length];
        for(int i = 0; i < toolsBar.Length; i++){
            if(toolsBar[i] == null) continue;
            UIBlock2D block = toolsBar[i].BaseArea;
            if(block != null) toolsOriginalBorder[i] = block.Border.Color;
        }

        flexOriginalBorder = new Color[flexBar.Length];
        for(int i = 0; i < flexBar.Length; i++){
            if(flexBar[i] == null) continue;
            UIBlock2D block = flexBar[i].BaseArea;
            if(block != null) flexOriginalBorder[i] = block.Border.Color;
        }

        if(petHotBar != null && petHotBar.BaseArea != null){
            petOriginalBorder = petHotBar.BaseArea.Border.Color;
        }
    }

    public void SetCategory(ItemCategory value){
        if(currentCategory == value) return;
        currentCategory = value;
        ClearSelection();
        UpdateUI();

        panelCategory.Text = value.ToString();
        panelCount.Text = $"{rowList.Slots.Count} items";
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
            valid.Add(data);
        }

        rowList.SetItems(valid.Count, (slot, i) => {
            InventorySaveData data = valid[i];
            ItemData item = IM.GetItemData(data.itemName);
            slot.Setup(item, data, SlotType.Inventory);
        });

        selectedSlot = null;
        RefreshInUseBorders();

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
            EquipPet(item);
            return;
        }

        if(Keyboard.current != null && Keyboard.current.shiftKey.isPressed){
            if(CanGoInFlex(item)) TryAddToEmptyFlex(item);
            return;
        }

        if(wasSelected){
            if(InventoryDragManager.Instance != null) InventoryDragManager.Instance.HandleSlotClicked(slot);
            return;
        }

        if(item.toolType != ToolType.None){
            int index = ToolTypeToIndex(item.toolType);
            if(index < 0) return;
            if(toolHotbar[index] == item) return;

            toolHotbar[index] = item;
            UpdateHotbarUI();
            RefreshInUseBorders();
            return;
        }

        if(CanGoInFlex(item) && !IsItemInFlex(item)){
            TryAddToEmptyFlex(item);
            return;
        }
    }

    void HandleHotbarSlotClicked(ItemSlotUI slot){
        if(slot == null) return;

        if(slot.IsToolHotbar){
            SelectTool(slot.SlotIndex);
            return;
        }

        if(slot.IsFlexHotbar){
            SelectFlex(slot.SlotIndex + 5);
            return;
        }

        if(slot.type == SlotType.PetHotbar){
            if(activePet != null) SelectSlot(slot);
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

    bool CanGoInFlex(ItemData item){
        if(item == null) return false;
        if(item.category == ItemCategory.Potions) return true;
        if(item.cropData != null) return true;
        return false;
    }

    bool IsItemInFlex(ItemData item){
        foreach(ItemData slot in flexHotbar)
            if(slot == item) return true;
        return false;
    }

    void TryAddToEmptyFlex(ItemData item){
        if(item == null) return;
        if(IsItemInFlex(item)) return;

        for(int i = 0; i < flexHotbar.Length; i++){
            if(flexHotbar[i] == null){
                flexHotbar[i] = item;
                UpdateHotbarUI();
                RefreshInUseBorders();
                return;
            }
        }
    }

    public bool AssignFlexFromGhost(int index, ItemData item){
        if(item == null) return false;
        if(index < 0 || index >= flexHotbar.Length) return false;
        if(!CanGoInFlex(item)) return false;

        int existingIndex = IndexOfFlex(item);

        if(existingIndex == index) return false;

        if(existingIndex >= 0){
            ItemData displaced = flexHotbar[index];
            flexHotbar[index] = item;
            flexHotbar[existingIndex] = displaced;
        }
        else flexHotbar[index] = item;

        UpdateHotbarUI();
        RefreshInUseBorders();
        return true;
    }

    int IndexOfFlex(ItemData item){
        for(int i = 0; i < flexHotbar.Length; i++)
            if(flexHotbar[i] == item) return i;
        return -1;
    }

    int ToolTypeToIndex(ToolType type){
        for(int i = 0; i < toolSlots.Length; i++)
            if(toolSlots[i] == type) return i;
        return -1;
    }
    #endregion

    #region PET
    public ItemData ActivePet => activePet;

    public void EquipPet(ItemData item){
        if(item == null) return;
        if(item.category != ItemCategory.Special) return;
        if(activePet == item) return;

        activePet = item;
        activePetName = item.itemName;

        if(PlayerStatsProvider.Instance != null)
            PlayerStatsProvider.Instance.SetPetModifier(item.statModifier, item.itemName);

        UpdateHotbarUI();
        RefreshInUseBorders();
    }
    #endregion

    #region HOTBAR
    public void SelectTool(int index){
        if(index < 0 || index >= toolSlots.Length) return;
        activeToolType = toolSlots[index];
        RefreshActiveItems();
        UpdateHotbarUI();
        RefreshInUseBorders();
    }

    public void SelectFlex(int slot){
        if(slot < 5 || slot > 10) return;
        activeFlexSlot = slot;
        RefreshActiveItems();
        UpdateHotbarUI();
        RefreshInUseBorders();
    }

    void UpdateHotbarUI(){
        for(int i = 0; i < toolsBar.Length; i++){
            ItemSlotUI slot = toolsBar[i];
            if(slot == null) continue;

            slot.Setup(toolHotbar[i], null, SlotType.ToolHotbar);
            slot.SetSlotIndex(i);
            slot.SetCountText("");
            slot.BaseArea.Border.Color = (toolSlots[i] == activeToolType) ? selectedBorderColor : toolsOriginalBorder[i];
        }

        for(int i = 0; i < flexBar.Length; i++){
            ItemSlotUI slot = flexBar[i];
            if(slot == null) continue;

            ItemData item = flexHotbar[i];
            slot.Setup(item, null, SlotType.FlexHotbar);
            slot.SetSlotIndex(i);

            if(item != null && IM != null)
                slot.SetCountText(IM.GetItemQuantity(item.itemName).ToString());
            else
                slot.SetCountText("");

            slot.BaseArea.Border.Color = (flexKeys[i] == activeFlexSlot) ? selectedBorderColor : flexOriginalBorder[i];
        }

        if(petHotBar != null){
            petHotBar.Setup(activePet, null, SlotType.PetHotbar);
            petHotBar.SetSlotIndex(0);
            petHotBar.SetCountText("");
            petHotBar.BaseArea.Border.Color = activePet != null ? petEquippedBorderColor : petOriginalBorder;
        }
    }

    void RefreshInUseBorders(){
        if(rowList == null) return;

        IReadOnlyList<ItemSlotUI> slots = rowList.Slots;
        for(int i = 0; i < slots.Count; i++){
            ItemSlotUI slot = slots[i];
            if(slot == null || slot.ItemData == null) continue;
            slot.BaseArea.Border.Color = IsItemInUse(slot.ItemData) ? inUseBorderColor : Color.cyan;
        }
    }

    bool IsItemInUse(ItemData item){
        if(item == activePet) return true;

        if(item.toolType != ToolType.None){
            int idx = ToolTypeToIndex(item.toolType);
            if(idx >= 0 && toolHotbar[idx] == item) return true;
        }

        if(CanGoInFlex(item)){
            foreach(ItemData slot in flexHotbar)
                if(slot == item) return true;
        }

        return false;
    }

    void RefreshActiveItems(){
        int toolIdx = ToolTypeToIndex(activeToolType);
        ItemData tool = (toolIdx >= 0) ? toolHotbar[toolIdx] : null;
        activeToolName = tool?.itemName ?? "(empty)";

        int flexIdx = activeFlexSlot - 5;
        ItemData flex = (flexIdx >= 0 && flexIdx < flexHotbar.Length) ? flexHotbar[flexIdx] : null;
        activeFlexName = flex?.itemName ?? "(empty)";

        activePetName = activePet?.itemName ?? "(empty)";
    }

    public ItemData ActiveTool => GetActiveToolItem();
    public ItemData ActiveFlexible => GetActiveFlexItem();

    public ItemData GetActiveToolItem(){
        int idx = ToolTypeToIndex(activeToolType);
        return (idx >= 0) ? toolHotbar[idx] : null;
    }

    public ItemData GetActiveFlexItem(){
        int idx = activeFlexSlot - 5;
        return (idx >= 0 && idx < flexHotbar.Length) ? flexHotbar[idx] : null;
    }

    public void CycleTool(int step){
        if(step == 0) return;
        int count = toolSlots.Length;
        int current = ToolTypeToIndex(activeToolType);
        if(current < 0) current = 0;
        int next = ((current + step) % count + count) % count;
        SelectTool(next);
    }

    public void CycleFlex(int step){
        if(step == 0) return;
        int count = flexHotbar.Length;
        int current = activeFlexSlot - 5;
        if(current < 0 || current >= count) current = 0;
        int next = ((current + step) % count + count) % count;
        SelectFlex(next + 5);
    }
    #endregion

    #region SAVE/LOAD
    public void GetHotbarForSave(out List<string> tools, out List<string> flex, out string pet, out int toolIndex, out int flexIndex){
        tools = new List<string>();
        for(int i = 0; i < toolHotbar.Length; i++)
            tools.Add(toolHotbar[i] != null ? toolHotbar[i].itemName : "");

        flex = new List<string>();
        for(int i = 0; i < flexHotbar.Length; i++)
            flex.Add(flexHotbar[i] != null ? flexHotbar[i].itemName : "");

        pet = activePet != null ? activePet.itemName : "";

        toolIndex = ToolTypeToIndex(activeToolType);
        if(toolIndex < 0) toolIndex = 0;

        flexIndex = activeFlexSlot - 5;
        if(flexIndex < 0 || flexIndex >= flexHotbar.Length) flexIndex = 0;
    }

    public void LoadHotbarFromSave(List<string> tools, List<string> flex, string pet, int toolIndex, int flexIndex){
        if(IM == null) IM = InventoryManager.Instance;

        if(tools != null){
            for(int i = 0; i < toolHotbar.Length; i++){
                string name = i < tools.Count ? tools[i] : "";
                toolHotbar[i] = string.IsNullOrEmpty(name) ? null : IM.GetItemData(name);
            }
        }

        if(flex != null){
            for(int i = 0; i < flexHotbar.Length; i++){
                string name = i < flex.Count ? flex[i] : "";
                flexHotbar[i] = string.IsNullOrEmpty(name) ? null : IM.GetItemData(name);
            }
        }

        activePet = string.IsNullOrEmpty(pet) ? null : IM.GetItemData(pet);
        activePetName = activePet != null ? activePet.itemName : "(empty)";

        if(toolIndex >= 0 && toolIndex < toolSlots.Length)
            activeToolType = toolSlots[toolIndex];

        if(flexIndex >= 0 && flexIndex < flexHotbar.Length)
            activeFlexSlot = flexIndex + 5;

        if(activePet != null && PlayerStatsProvider.Instance != null)
            PlayerStatsProvider.Instance.SetPetModifier(activePet.statModifier, activePet.itemName);

        PruneEmptyFlexEntries();
        RefreshActiveItems();
        UpdateHotbarUI();
        RefreshInUseBorders();
    }
    #endregion
}