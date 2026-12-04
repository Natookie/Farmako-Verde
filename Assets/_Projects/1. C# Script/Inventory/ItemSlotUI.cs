using UnityEngine;
using Nova;
using NaughtyAttributes;

public enum SlotType { Inventory, Ingredient, Brewing, ShrineOffer }

[RequireComponent(typeof(Nova.Interactable))]
[RequireComponent(typeof(CoreButton))]
public class ItemSlotUI : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private ItemView itemView;
    [SerializeField] private CoreButton coreButton;
    [Space(10)]
    [SerializeField] private UIBlock2D baseArea;
    [SerializeField] private TextBlock qtyTextBlock;

    [Header("MODE")]
    public SlotType type;

    [Header("QUICK DEBUG")]
    [ReadOnly] private bool showItemName = true;

    private ItemData itemData;
    private InventorySaveData saveData;
    private string overrideCountText;
    private bool needsVisualRefresh;
    private int shrineIndex = -1;
    private int slotIndex = -1;

    public ItemData ItemData => itemData;
    public UIBlock2D BaseArea => baseArea;
    public TextBlock QtyTextBlock => qtyTextBlock;

    public int ShrineIndex => shrineIndex;
    public int SlotIndex => slotIndex;
    public bool IsInteractable => coreButton != null && coreButton.IsInteractable;

    void Awake(){
        if(baseArea == null) baseArea = GetComponent<UIBlock2D>();
        if(itemView == null) itemView = GetComponent<ItemView>();
        if(coreButton == null) coreButton = GetComponent<CoreButton>();
    }

    void OnEnable(){
        if(coreButton != null) coreButton.OnClicked += HandleClicked;

        if(needsVisualRefresh){
            ApplyVisuals();
            needsVisualRefresh = false;
        }
    }

    void OnDisable(){
        if(coreButton != null) coreButton.OnClicked -= HandleClicked;
    }

    #region SETUP
    public void Setup(ItemData item, InventorySaveData data, SlotType slotType){
        type = slotType;
        itemData = item;
        saveData = data;
        overrideCountText = null;

        ConfigureVisibility();
        TryApplyVisuals();
    }

    public void SetupIngredient(ItemData item, int have, int need){
        type = SlotType.Ingredient;
        itemData = item;
        saveData = null;
        overrideCountText = $"{have} / {need}";

        ConfigureVisibility();
        TryApplyVisuals();
    }

    public void SetBorderColor(Color color){
        if(baseArea != null) baseArea.Border.Color = color;
    }

    public void SetSlotIndex(int index) => slotIndex = index;
    public void SetShrineIndex(int index) => shrineIndex = index;

    public void SetInteractable(bool enable){
        if(coreButton != null) coreButton.SetInteractable(enable);
    }
    #endregion

    #region VISUALS
    void ConfigureVisibility(){
        switch(type){
            case SlotType.Inventory: showItemName = false; break;
            case SlotType.Brewing: showItemName = true; break;
            case SlotType.ShrineOffer: showItemName = true; break;
            case SlotType.Ingredient: showItemName = false; break;
        }
    }

    void TryApplyVisuals(){
        if(!gameObject.activeInHierarchy){
            needsVisualRefresh = true;
            return;
        }

        if(ApplyVisuals()) needsVisualRefresh = false;
        else needsVisualRefresh = true;
    }

    bool ApplyVisuals(){
        if(itemView == null) itemView = GetComponent<ItemView>();
        if(itemView == null) return false;

        SlotItemView slotView = itemView.Visuals as SlotItemView;
        if(slotView == null) return false;

        slotView.itemNameText.Text = showItemName ? itemData.itemName : "";
        slotView.itemIcon.SetImage(itemData.itemIcon);
        slotView.itemBlock.Color = GetCategoryColor(itemData.category);

        if(!string.IsNullOrEmpty(overrideCountText)) slotView.itemCountText.Text = overrideCountText;
        else if(saveData != null) slotView.itemCountText.Text = saveData.quantity.ToString();
        else slotView.itemCountText.Text = "";

        return true;
    }

    Color GetCategoryColor(ItemCategory category){
        return category switch{
            ItemCategory.Crops        => new Color(0.4f, 0.8f, 0.3f),
            ItemCategory.Minerals     => new Color(0.6f, 0.6f, 0.7f),
            ItemCategory.MonsterLoots => new Color(0.8f, 0.3f, 0.3f),
            ItemCategory.Potions      => new Color(0.5f, 0.3f, 0.8f),
            ItemCategory.Tools        => new Color(0.7f, 0.5f, 0.3f),
            ItemCategory.Eggs         => new Color(0.184f, 0.678f, 0.306f, 1.000f),
            ItemCategory.Special      => new Color(0.9f, 0.8f, 0.3f),
            _                         => Color.white
        };
    }
    #endregion

    void HandleClicked(){
        if(itemData == null) return;

        switch(type){
            case SlotType.Inventory:
                if(InventoryDragManager.Instance != null) InventoryDragManager.Instance.HandleSlotClicked(this);
                break;
            case SlotType.Brewing:
                if(BrewingUI.Instance != null) BrewingUI.Instance.OnRecipeClicked(itemData);
                break;
            case SlotType.ShrineOffer:
                if(ShrineUI.Instance != null) ShrineUI.Instance.OnOfferClicked(this);
                break;
        }
    }

    public void SetCountText(string text){
        overrideCountText = text;
        if(Application.isPlaying) TryApplyVisuals();
    }
}