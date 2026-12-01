using UnityEngine;
using Nova;

public enum SlotType { Inventory, Ingredient, Brewing, ShrineOffer }

[RequireComponent(typeof(Nova.Interactable))]
public class ItemSlotUI : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private UIBlock2D clickArea;
    [SerializeField] private ItemView itemView;

    [Header("MODE")]
    public SlotType type;

    [Header("QUICK DEBUG")]
    [SerializeField] private bool showItemName = true;

    private ItemData itemData;
    private InventorySaveData saveData;
    private string overrideCountText;
    private bool needsVisualRefresh;
    private int shrineIndex = -1;

    public ItemData ItemData => itemData;
    public UIBlock2D ClickArea => clickArea;
    public int ShrineIndex => shrineIndex;

    void Awake(){
        if(clickArea == null) clickArea = GetComponent<UIBlock2D>();
        if(itemView == null) itemView = GetComponent<ItemView>();
        clickArea.AddGestureHandler<Gesture.OnClick>(OnClick);
    }

    void OnEnable(){
        if(needsVisualRefresh){
            ApplyVisuals();
            needsVisualRefresh = false;
        }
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
        if(clickArea != null) clickArea.Border.Color = color;
    }
    #endregion

    #region VISUALS
    void ConfigureVisibility(){
        switch(type){
            case SlotType.Inventory:
            case SlotType.Brewing:
            case SlotType.ShrineOffer:
            case SlotType.Ingredient:
                showItemName = false;
                break;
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

    public void SetShrineIndex(int index) => shrineIndex = index;

    #region CLICK
    void OnClick(Gesture.OnClick evt){
        if(itemData == null) return;

        switch(type){
            case SlotType.Inventory:
                InventoryUI.Instance.OnInventorySlotClicked(this);
                break;
            case SlotType.Brewing:
                BrewingUI.Instance.OnRecipeClicked(itemData);
                break;
            case SlotType.ShrineOffer:
                ShrineUI.Instance.OnOfferClicked(this);
                break;
        }
    }
    #endregion
}