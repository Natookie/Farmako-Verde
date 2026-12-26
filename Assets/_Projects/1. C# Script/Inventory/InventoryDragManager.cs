using UnityEngine;
using UnityEngine.InputSystem;
using Nova;
using NaughtyAttributes;

public class InventoryDragManager : MonoBehaviour
{
    public static InventoryDragManager Instance { get; private set; }

    [Header("REFERENCES")]
    [SerializeField] private InventoryUI inventoryUI;

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool hasGhost;
    [ReadOnly] public string ghostItemName;
    [ReadOnly] public int ghostQuantity;

    public bool HasGhost => hasGhost;

    private ItemSlotUI sourceSlot;
    private ItemData ghostItemData;
    private bool slotClickedThisFrame;
    private bool pendingClickResolve;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void OnDestroy(){
        if(Instance == this) Instance = null;
    }

    void Update(){
        if(Mouse.current == null || Keyboard.current == null) return;

        if(pendingClickResolve){
            pendingClickResolve = false;
            if(hasGhost && !slotClickedThisFrame) Cancel();
            slotClickedThisFrame = false;
        }

        if(hasGhost){
            if(Mouse.current.rightButton.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame){
                Cancel();
                return;
            }
        }

        if(Mouse.current.leftButton.wasPressedThisFrame) pendingClickResolve = true;
    }

    public void HandleSlotClicked(ItemSlotUI slot){
        Debug.Log("-2");
        if(slot == null) return;

        slotClickedThisFrame = true;
        if(hasGhost){
            ResolveDrop(slot);
            return;
        }

        Debug.Log("-1");
        if(slot.type != SlotType.Inventory) return;
        Debug.Log("0");
        if(slot.ItemData == null) return;
        Debug.Log("1");

        if(inventoryUI.IsSlotSelected(slot)){
            if(!CanCreateGhost(slot.ItemData)) return;
            if(ItemTooltipUI.Instance != null) ItemTooltipUI.Instance.Hide();
            StartGhost(slot);
            Debug.Log("2");
            return;
        }

        inventoryUI.HandleInventorySlotClicked(slot);
        Debug.Log("3");
    }

    bool CanCreateGhost(ItemData item){
        if(item == null) return false;
        if(item.category == ItemCategory.Potions) return true;
        if(item.cropData != null) return true;
        return false;
    }

    bool CanDropOnFlex(ItemData item) => CanCreateGhost(item);

    void StartGhost(ItemSlotUI slot){
        sourceSlot = slot;
        ghostItemData = slot.ItemData;
        ghostItemName = ghostItemData.itemName;
        ghostQuantity = inventoryUI.GetItemQuantity(ghostItemData.itemName);

        hasGhost = true;

        if(InventoryGhostUI.Instance != null) InventoryGhostUI.Instance.Show(ghostItemData.itemIcon, ghostQuantity);
        inventoryUI.ClearSelection();
    }

    void ResolveDrop(ItemSlotUI target){
        if(target == null){
            Cancel();
            return;
        }

        switch(target.type){
            case SlotType.Inventory:
                if(target.ItemData == null) break;
                inventoryUI.TrySwapInventory(sourceSlot, target);
                break;

            case SlotType.FlexHotbar:
                if(!CanDropOnFlex(ghostItemData)) break;
                if(target.SlotIndex < 0) break;
                inventoryUI.AssignFlexFromGhost(target.SlotIndex, ghostItemData);
                break;

            case SlotType.ToolHotbar:
            case SlotType.PetHotbar:
            case SlotType.Brewing:
            case SlotType.ShrineOffer:
            case SlotType.Ingredient:
                break;
        }

        EndGhost();
        inventoryUI.ClearSelection();
        inventoryUI.UpdateUI();
    }

    public void Cancel(){
        if(!hasGhost) return;

        EndGhost();
        inventoryUI.ClearSelection();
        inventoryUI.UpdateUI();
    }

    void EndGhost(){
        if(InventoryGhostUI.Instance != null) InventoryGhostUI.Instance.Hide();

        ghostItemData = null;
        sourceSlot = null;
        hasGhost = false;
        ghostItemName = "";
        ghostQuantity = 0;
    }

    public void ForceCancelFromPanelClose(){
        if(hasGhost) Cancel();
        if(ItemTooltipUI.Instance != null) ItemTooltipUI.Instance.Hide();
    }
}