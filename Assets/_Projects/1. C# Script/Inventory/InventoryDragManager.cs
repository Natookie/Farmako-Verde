using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Nova;
using NaughtyAttributes;
using System.Collections;
using TMPro;

public class InventoryDragManager : MonoBehaviour
{
    public static InventoryDragManager Instance { get; private set; }

    [Header("REFERENCES")]
    [SerializeField] private InventoryUI inventoryUI;
    [SerializeField] private Canvas ghostCanvas;
    [SerializeField] private GameObject ghostPrefab;
    [SerializeField] private RectTransform ghostParent;

    [Header("GHOST")]
    [SerializeField] private Vector2 ghostOffset = Vector2.zero;
    [SerializeField] private Color ghostDimColor = new Color(1f, 1f, 1f, 0.6f);
    [SerializeField] private Vector2 ghostSize = new Vector2(64f, 64f);

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool hasGhost;
    [ReadOnly] public string ghostItemName;
    [ReadOnly] public int ghostQuantity;

    private ItemSlotUI sourceSlot;
    private ItemData ghostItemData;
    private GameObject ghostInstance;
    private Image ghostImage;
    private TMP_Text ghostText;
    private RectTransform ghostRect;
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

        if(Mouse.current.leftButton.wasPressedThisFrame){
            slotClickedThisFrame = false;
            pendingClickResolve = true;
        }

        if(hasGhost) UpdateGhostPosition();
    }

    public void HandleSlotClicked(ItemSlotUI slot){
        if(slot == null) return;

        slotClickedThisFrame = true;

        if(hasGhost){
            ResolveDrop(slot);
            return;
        }

        if(slot.ItemData == null) return;
        if(slot.type != SlotType.Inventory) return;

        if(inventoryUI.IsSlotSelected(slot)){
            if(!CanCreateGhost(slot.ItemData)) return;
            StartGhost(slot);
            return;
        }

        inventoryUI.HandleInventorySlotClicked(slot);
    }

    public void HandleHotbarSlotClicked(HotbarSlotUI slot){
        if(slot == null) return;

        slotClickedThisFrame = true;

        if(!hasGhost || ghostItemData == null){
            if(slot.IsToolBar) inventoryUI.SelectTool(slot.Index);
            else inventoryUI.SelectFlex(slot.Index + 5);
            return;
        }

        if(slot.IsToolBar || !CanDropOnFlex(ghostItemData)){
            Cancel();
            return;
        }

        if(!inventoryUI.AssignFlexFromGhost(slot.Index, ghostItemData)){
            Cancel();
            return;
        }

        StartCoroutine(DestroyGhost());
        inventoryUI.ClearSelection();
    }

    bool CanCreateGhost(ItemData item){
        if(item == null) return false;
        if(item.category == ItemCategory.Potions) return true;
        if(item.cropData != null) return true;
        return false;
    }

    bool CanDropOnFlex(ItemData item) => CanCreateGhost(item);

    void StartGhost(ItemSlotUI slot){
        if(ghostPrefab == null){
            Debug.LogError("InventoryDragManager: ghostPrefab is not assigned!", this);
            return;
        }

        sourceSlot = slot;
        ghostItemData = slot.ItemData;
        ghostItemName = ghostItemData.itemName;
        ghostQuantity = inventoryUI.GetItemQuantity(ghostItemData.itemName);

        Transform parent = ghostParent != null ? ghostParent : (ghostCanvas != null ? ghostCanvas.transform : null);
        if(parent == null){
            Debug.LogError("InventoryDragManager: ghostParent or ghostCanvas must be assigned!", this);
            return;
        }

        ghostInstance = Instantiate(ghostPrefab, parent);
        ghostInstance.name = "Drag Ghost";
        ghostRect = ghostInstance.GetComponent<RectTransform>();
        if(ghostRect != null) ghostRect.sizeDelta = ghostSize;

        ghostImage = ghostInstance.GetComponentInChildren<Image>(true);
        ghostText = ghostInstance.GetComponentInChildren<TMP_Text>(true);

        if(ghostImage != null){
            ghostImage.sprite = ghostItemData.itemIcon;
            ghostImage.color = ghostDimColor;
            ghostImage.raycastTarget = false;
        }

        if(ghostText != null){
            ghostText.text = ghostQuantity.ToString();
            ghostText.raycastTarget = false;
        }

        hasGhost = true;
        UpdateGhostPosition();

        inventoryUI.ClearSelection();
    }

    void UpdateGhostPosition(){
        if(ghostRect == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            ghostRect.parent as RectTransform,
            Mouse.current.position.ReadValue(),
            ghostCanvas != null && ghostCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? ghostCanvas.worldCamera : null,
            out Vector2 localPoint
        );

        ghostRect.anchoredPosition = localPoint + ghostOffset;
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
            case SlotType.Brewing:
                break;
            case SlotType.ShrineOffer:
                break;
            case SlotType.Ingredient:
                break;
        }

        StartCoroutine(DestroyGhost());
        inventoryUI.ClearSelection();
        inventoryUI.UpdateUI();
    }

    public void Cancel(){
        if(!hasGhost) return;

        StartCoroutine(DestroyGhost());
        inventoryUI.ClearSelection();
        inventoryUI.UpdateUI();
    }

    IEnumerator DestroyGhost(){
        ghostInstance.SetActive(false);
        yield return new WaitForSeconds(.2f);
        if(ghostInstance != null) Destroy(ghostInstance);

        ghostInstance = null;
        ghostImage = null;
        ghostText = null;
        ghostRect = null;
        ghostItemData = null;
        sourceSlot = null;
        hasGhost = false;
        ghostItemName = "";
        ghostQuantity = 0;
    }

    public void ForceCancelFromPanelClose(){
        if(hasGhost){
            Cancel();
        }
    }
}