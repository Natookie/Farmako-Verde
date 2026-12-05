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
    [SerializeField] ItemDatabase itemDatabase;
    [ReadOnly] public ItemCategory currentCategory = ItemCategory.All;

    [Header("HOTBAR")]
    [SerializeField] private ItemView[] toolsBar = new ItemView[4];
    [SerializeField] private ItemView[] flexBar = new ItemView[6];
    [SerializeField] private ItemView petHotBar;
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
    private List<ItemSlotUI> spawnedSlots = new List<ItemSlotUI>();
    private ItemSlotUI selectedSlot;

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

        if(PanelManager.Instance != null) PanelManager.Instance.OnPanelToggled += HandlePanelToggled;
        if(IM != null) IM.OnInventoryChanged += HandleInventoryChanged;
        if(activePet != null && PlayerStatsProvider.Instance != null)
        PlayerStatsProvider.Instance.SetPetModifier(activePet.statModifier, activePet.itemName);

        ShowCharacterPanel();
        StartCoroutine(DelayedUpdate());
    }

    IEnumerator DelayedUpdate(){
        yield return new WaitForEndOfFrame();
        UpdateUI();
        RefreshActiveItems();
        UpdateHotbarUI();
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
        PruneEmptyFlexEntries();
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
            UIBlock2D block = toolsBar[i].GetComponent<UIBlock2D>();
            if(block != null) toolsOriginalBorder[i] = block.Border.Color;
        }

        flexOriginalBorder = new Color[flexBar.Length];
        for(int i = 0; i < flexBar.Length; i++){
            if(flexBar[i] == null) continue;
            UIBlock2D block = flexBar[i].GetComponent<UIBlock2D>();
            if(block != null) flexOriginalBorder[i] = block.Border.Color;
        }

        if(petHotBar != null){
            UIBlock2D block = petHotBar.GetComponent<UIBlock2D>();
            if(block != null) petOriginalBorder = block.Border.Color;
        }
    }

    public void SetCategory(ItemCategory value){
        if(currentCategory == value) return;
        currentCategory = value;
        ClearSelection();
        UpdateUI();

        panelCategory.Text = value.ToString();
        panelCount.Text = $"{spawnedSlots.Count} items";
    }

    public void UpdateUI(){
        if(IM == null){
            Debug.LogError("IM is null!");
            return;
        }

        GameObject slotPrefab = GameAssets.Instance != null ? GameAssets.Instance.itemSlotPrefab : null;
        if(slotPrefab == null){
            Debug.LogError("GameAssets.itemSlotPrefab is not assigned!");
            return;
        }

        ClearSlots();

        List<InventorySaveData> items = IM.GetItemsByCategory(currentCategory);
        for(int i = 0; i < items.Count; i++){
            InventorySaveData data = items[i];
            ItemData item = IM.GetItemData(data.itemName);
            if(item == null) continue;

            GameObject slotObj = Instantiate(slotPrefab, inventoryParent);
            slotObj.name = "Inventory Slot";
            ItemSlotUI slotUI = slotObj.GetComponent<ItemSlotUI>();
            if(slotUI != null){
                slotUI.Setup(item, data, SlotType.Inventory);
                slotUI.SetSlotIndex(i);
                spawnedSlots.Add(slotUI);
            }
        }

        selectedSlot = null;
        RefreshInUseBorders();
    }

    void ClearSlots(){
        foreach(ItemSlotUI slot in spawnedSlots)
            if(slot != null) Destroy(slot.gameObject);
        spawnedSlots.Clear();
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
            ItemView view = toolsBar[i];
            if(view == null) continue;

            SlotItemView slotView = view.Visuals as SlotItemView;
            if(slotView == null) continue;

            ItemData item = toolHotbar[i];

            if(item != null){
                slotView.itemCountText.Text = IM.GetItemQuantity(item.itemName).ToString();
                slotView.itemIcon.SetImage(item.itemIcon);
            }
            else{
                slotView.itemCountText.Text = "";
                slotView.itemIcon.SetImage((Sprite)null);
            }

            UIBlock2D block = view.GetComponent<UIBlock2D>();
            if(block != null){
                bool isActive = toolSlots[i] == activeToolType;
                block.Border.Color = isActive ? selectedBorderColor : toolsOriginalBorder[i];
            }
        }

        for(int i = 0; i < flexBar.Length; i++){
            ItemView view = flexBar[i];
            if(view == null) continue;

            SlotItemView slotView = view.Visuals as SlotItemView;
            if(slotView == null) continue;

            ItemData item = flexHotbar[i];

            if(item != null){
                slotView.itemCountText.Text = IM.GetItemQuantity(item.itemName).ToString();
                slotView.itemIcon.SetImage(item.itemIcon);
            }
            else{
                slotView.itemCountText.Text = "";
                slotView.itemIcon.SetImage((Sprite)null);
            }

            UIBlock2D block = view.GetComponent<UIBlock2D>();
            if(block != null){
                bool isActive = flexKeys[i] == activeFlexSlot;
                block.Border.Color = isActive ? selectedBorderColor : flexOriginalBorder[i];
            }
        }

        if(petHotBar != null){
            SlotItemView petView = petHotBar.Visuals as SlotItemView;
            if(petView != null){
                petView.itemCountText.Text = "";
                petView.itemIcon.SetImage(activePet != null ? activePet.itemIcon : (Sprite)null);
                UIBlock2D block = petHotBar.GetComponent<UIBlock2D>();
                if(block != null) block.Border.Color = activePet != null ? petEquippedBorderColor : petOriginalBorder;
            }
        }
    }

    void RefreshInUseBorders(){
        foreach(ItemSlotUI slot in spawnedSlots){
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
}