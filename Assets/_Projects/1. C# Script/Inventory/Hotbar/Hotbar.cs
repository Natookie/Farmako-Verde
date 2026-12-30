using UnityEngine;
using System.Collections.Generic;
using NaughtyAttributes;
using Nova;

public class Hotbar : MonoBehaviour
{
    public static Hotbar Instance { get; private set; }

    [Header("HOTBAR SLOTS")]
    [SerializeField] private ItemSlotUI[] toolsBar = new ItemSlotUI[4];
    [SerializeField] private ItemSlotUI[] flexBar = new ItemSlotUI[6];
    [SerializeField] private ItemSlotUI petHotBar;

    [Header("COLORS")]
    [SerializeField] private Color selectedBorderColor = Color.green;
    [SerializeField] private Color inUseBorderColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private Color petEquippedBorderColor = new Color(0.9f, 0.8f, 0.3f);

    [Header("HOTBAR DEFAULTS")]
    [SerializeField] private ItemData staff;
    [SerializeField] private ItemData pickaxe;
    [SerializeField] private ItemData hoe;
    [SerializeField] private ItemData wateringCan;
    [SerializeField] private ItemData cropSeed;
    [SerializeField] private ItemData dog;

    [Header("QUICK DEBUG")]
    [ReadOnly] public ToolType activeToolType;
    [ReadOnly] public int activeFlexSlot;
    [ReadOnly] public string activeToolName;
    [ReadOnly] public string activeFlexName;
    [ReadOnly] public string activePetName;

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
    private bool initialized;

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
        flexHotbar[0] = cropSeed;

        activePet = dog;
        activePetName = activePet != null ? activePet.itemName : "(empty)";

        AssignSlotIndices();

        if(IM != null) IM.OnInventoryChanged += HandleInventoryChanged;

        if(activePet != null && PlayerStatsProvider.Instance != null)
            PlayerStatsProvider.Instance.SetPetModifier(activePet.statModifier, activePet.itemName);

        RefreshActiveItems();
        UpdateHotbarUI();
        initialized = true;
    }

    void OnDestroy(){
        if(IM != null) IM.OnInventoryChanged -= HandleInventoryChanged;
    }

    void AssignSlotIndices(){
        for(int i = 0; i < toolsBar.Length; i++)
            if(toolsBar[i] != null) toolsBar[i].SetSlotIndex(i);

        for(int i = 0; i < flexBar.Length; i++)
            if(flexBar[i] != null) flexBar[i].SetSlotIndex(i);

        if(petHotBar != null) petHotBar.SetSlotIndex(0);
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

        if(petHotBar != null && petHotBar.BaseArea != null)
            petOriginalBorder = petHotBar.BaseArea.Border.Color;
    }

    void HandleInventoryChanged(){
        if(!initialized) return;
        PruneEmptyFlexEntries();
        UpdateHotbarUI();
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

    public void RemoveSlot(ItemSlotUI slot){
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
    }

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

        QuestEvents.Equipped(item);
    }

    public void SelectTool(int index){
        if(index < 0 || index >= toolSlots.Length) return;
        activeToolType = toolSlots[index];
        RefreshActiveItems();
        UpdateHotbarUI();
    }

    public void SelectFlex(int slot){
        if(slot < 5 || slot > 10) return;
        activeFlexSlot = slot;
        RefreshActiveItems();
        UpdateHotbarUI();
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

    public void AssignToolFromItem(ItemData item){
        if(item == null) return;
        if(item.toolType == ToolType.None) return;

        int index = ToolTypeToIndex(item.toolType);
        if(index < 0) return;
        if(toolHotbar[index] == item) return;

        toolHotbar[index] = item;
        UpdateHotbarUI();

        QuestEvents.Equipped(item);
    }

    public bool TryAddToEmptyFlex(ItemData item){
        if(item == null) return false;
        if(!CanGoInFlex(item)) return false;
        if(IsItemInFlex(item)) return false;

        for(int i = 0; i < flexHotbar.Length; i++){
            if(flexHotbar[i] == null){
                flexHotbar[i] = item;
                UpdateHotbarUI();
                QuestEvents.Equipped(item);
                return true;
            }
        }
        return false;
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

        QuestEvents.Equipped(item);
        return true;
    }

    public bool CanGoInFlex(ItemData item){
        if(item == null) return false;
        if(item.category == ItemCategory.Potions) return true;
        if(item.cropData != null) return true;
        return false;
    }

    public bool IsItemInFlex(ItemData item){
        foreach(ItemData slot in flexHotbar)
            if(slot == item) return true;
        return false;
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

    public bool IsItemInUse(ItemData item){
        if(item == null) return false;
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

    public ItemData GetActiveToolItem(){
        int idx = ToolTypeToIndex(activeToolType);
        return (idx >= 0) ? toolHotbar[idx] : null;
    }

    public ItemData GetActiveFlexItem(){
        int idx = activeFlexSlot - 5;
        return (idx >= 0 && idx < flexHotbar.Length) ? flexHotbar[idx] : null;
    }

    public ItemData ActiveTool => GetActiveToolItem();
    public ItemData ActiveFlexible => GetActiveFlexItem();

    void RefreshActiveItems(){
        int toolIdx = ToolTypeToIndex(activeToolType);
        ItemData tool = (toolIdx >= 0) ? toolHotbar[toolIdx] : null;
        activeToolName = tool?.itemName ?? "(empty)";

        int flexIdx = activeFlexSlot - 5;
        ItemData flex = (flexIdx >= 0 && flexIdx < flexHotbar.Length) ? flexHotbar[flexIdx] : null;
        activeFlexName = flex?.itemName ?? "(empty)";

        activePetName = activePet?.itemName ?? "(empty)";
    }

    public void UpdateHotbarUI(){
        if(toolsBar != null){
            for(int i = 0; i < toolsBar.Length; i++){
                ItemSlotUI slot = toolsBar[i];
                if(slot == null) continue;

                slot.Setup(toolHotbar[i], null, SlotType.ToolHotbar);
                slot.SetSlotIndex(i);
                slot.SetCountText("");
                slot.BaseArea.Border.Color = (toolSlots[i] == activeToolType) ? selectedBorderColor : toolsOriginalBorder[i];
            }
        }

        if(flexBar != null){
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
        }

        if(petHotBar != null){
            petHotBar.Setup(activePet, null, SlotType.PetHotbar);
            petHotBar.SetSlotIndex(0);
            petHotBar.SetCountText("");
            petHotBar.BaseArea.Border.Color = activePet != null ? petEquippedBorderColor : petOriginalBorder;
        }
    }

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
    }
}