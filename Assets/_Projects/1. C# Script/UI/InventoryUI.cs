using UnityEngine;
using System.Collections.Generic;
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
    [SerializeField] private Color selectedBorderColor = Color.green;
    [SerializeField] private Color inUseBorderColor = new Color(0.3f, 1f, 0.3f);
    [Space(10)]
    [ReadOnly] public ToolType activeToolType;
    [ReadOnly] public int activeFlexSlot;
    [ReadOnly] public string activeToolName;
    [ReadOnly] public string activeFlexName;

    [Header("STARTER TOOL [DEBUG]")]
    [SerializeField] private ItemData staff;
    [SerializeField] private ItemData pickaxe;
    [SerializeField] private ItemData hoe;
    [SerializeField] private ItemData wateringCan;
    [Space(10)]
    [SerializeField] private ItemData wheatSeed;

    private static readonly ToolType[] toolSlots = {
        ToolType.Staff,
        ToolType.Pickaxe,
        ToolType.Hoe,
        ToolType.WateringCan,
    };
    private static readonly int[] flexKeys = {5, 6, 7, 8, 9, 10};

    private Color[] toolsOriginalBorder;
    private Color[] flexOriginalBorder;

    private ItemData[] toolHotbar = new ItemData[4];
    private ItemData[] flexHotbar = new ItemData[6];
    private int nextFlexIndex = 0;

    private InventoryManager IM;
    private List<ItemSlotUI> spawnedSlots = new List<ItemSlotUI>();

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

        UpdateUI();
        RefreshActiveItems();
        UpdateHotbarUI();

        if(PanelManager.Instance != null)
            PanelManager.Instance.OnPanelToggled += HandlePanelToggled;

        if(IM != null)
            IM.OnInventoryChanged += HandleInventoryChanged;
    }

    void OnDestroy(){
        if(PanelManager.Instance != null)
            PanelManager.Instance.OnPanelToggled -= HandlePanelToggled;

        if(IM != null)
            IM.OnInventoryChanged -= HandleInventoryChanged;
    }

    void HandlePanelToggled(string panelName, bool isOpen){
        if(panelName == "Inventory" && isOpen)
            UpdateUI();
    }

    void HandleInventoryChanged(){
        if(PanelManager.Instance == null) return;
        if(PanelManager.Instance.currentPanelName != "Inventory") return;
        UpdateUI();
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
    }

    public void SetCategory(ItemCategory value){
        if(currentCategory == value) return;
        currentCategory = value;
        UpdateUI();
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
        foreach(InventorySaveData data in items){
            ItemData item = IM.GetItemData(data.itemName);
            if(item == null) continue;

            GameObject slotObj = Instantiate(slotPrefab, inventoryParent);
            slotObj.name = "Inventory Slot";
            ItemSlotUI slotUI = slotObj.GetComponent<ItemSlotUI>();
            if(slotUI != null){
                slotUI.Setup(item, data, SlotType.Inventory);
                spawnedSlots.Add(slotUI);
            }
        }

        RefreshInUseBorders();
    }

    void ClearSlots(){
        foreach(ItemSlotUI slot in spawnedSlots)
            if(slot != null) Destroy(slot.gameObject);
        spawnedSlots.Clear();
    }

    #region SLOT CLICK
    public void OnInventorySlotClicked(ItemSlotUI slot){
        ItemData item = slot.ItemData;
        if(item == null) return;

        if(item.toolType != ToolType.None){
            int index = ToolTypeToIndex(item.toolType);
            if(index < 0) return;
            if(toolHotbar[index] == item) return;

            toolHotbar[index] = item;
            UpdateHotbarUI();
            RefreshInUseBorders();
            return;
        }

        if(item.category == ItemCategory.Potions){
            if(IsPotionInFlex(item)) return;
            AddPotionToFlex(item);
            UpdateHotbarUI();
            RefreshInUseBorders();
        }
    }

    bool IsPotionInFlex(ItemData potion){
        foreach(ItemData slot in flexHotbar)
            if(slot == potion) return true;
        return false;
    }

    void AddPotionToFlex(ItemData potion){
        for(int i = 0; i < flexHotbar.Length; i++){
            int check = (nextFlexIndex + i) % flexHotbar.Length;
            if(flexHotbar[check] == null){
                flexHotbar[check] = potion;
                nextFlexIndex = (check + 1) % flexHotbar.Length;
                return;
            }
        }

        flexHotbar[nextFlexIndex] = potion;
        nextFlexIndex = (nextFlexIndex + 1) % flexHotbar.Length;
    }

    int ToolTypeToIndex(ToolType type){
        for(int i = 0; i < toolSlots.Length; i++)
            if(toolSlots[i] == type) return i;
        return -1;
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
            else slotView.itemCountText.Text = "";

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
            else slotView.itemCountText.Text = "";

            UIBlock2D block = view.GetComponent<UIBlock2D>();
            if(block != null){
                bool isActive = flexKeys[i] == activeFlexSlot;
                block.Border.Color = isActive ? selectedBorderColor : flexOriginalBorder[i];
            }
        }
    }

    void RefreshInUseBorders(){
        foreach(ItemSlotUI slot in spawnedSlots){
            if(slot == null || slot.ItemData == null) continue;
            slot.ClickArea.Border.Color = IsItemInUse(slot.ItemData) ? inUseBorderColor : Color.cyan;
        }
    }

    bool IsItemInUse(ItemData item){
        if(item.toolType != ToolType.None){
            int idx = ToolTypeToIndex(item.toolType);
            if(idx >= 0 && toolHotbar[idx] == item) return true;
        }

        if(item.category == ItemCategory.Potions){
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