using UnityEngine;
using Nova;
using NaughtyAttributes;
using System.Collections;
using TMPro;

public enum SlotType { Inventory, Ingredient, Brewing, ShrineOffer, FlexHotbar, ToolHotbar, PetHotbar }
public enum CountVisibility { Auto, Always, Never }

[RequireComponent(typeof(Nova.Interactable))]
[RequireComponent(typeof(CoreButton))]
public class ItemSlotUI : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private ItemView itemView;
    [SerializeField] private CoreButton coreButton;
    [SerializeField] private TextMeshPro tmp;
    [Space(10)]
    [SerializeField] private UIBlock2D baseArea;
    [SerializeField] private GameObject qtyBlock;
    [SerializeField] private TextBlock qtyTextBlock;

    [Header("MODE")]
    public SlotType type;
    public CountVisibility countVisibility;
    [ReadOnly] public bool showItemName = true;
    [SerializeField] private Sprite nullSprite;

    [Header("TWEAKS")]
    [SerializeField] private float blockSize = 2f;
    [SerializeField, ReadOnly] private float originalBlockSize;
    [SerializeField, ReadOnly] private float originalTextSize;
    [SerializeField, ReadOnly] private float textSizeRatio = 0.5f;

    private ItemData itemData;
    private InventorySaveData saveData;
    private string overrideCountText;
    private bool needsVisualRefresh;
    private int shrineIndex = -1;
    private int slotIndex = -1;

    public ItemData ItemData => itemData;
    public UIBlock2D BaseArea => baseArea;
    public TextBlock QtyTextBlock => qtyTextBlock;
    public bool ShowItemName => showItemName;

    public int ShrineIndex => shrineIndex;
    public int SlotIndex => slotIndex;
    public bool IsInteractable => coreButton != null && coreButton.IsInteractable;

    public bool IsHotbar => type == SlotType.FlexHotbar || type == SlotType.ToolHotbar || type == SlotType.PetHotbar;
    public bool IsFlexHotbar => type == SlotType.FlexHotbar;
    public bool IsToolHotbar => type == SlotType.ToolHotbar;

    void Awake(){
        if(baseArea == null) baseArea = GetComponent<UIBlock2D>();
        if(itemView == null) itemView = GetComponent<ItemView>();
        if(coreButton == null) coreButton = GetComponent<CoreButton>();

        if(coreButton != null){
            coreButton.SetIconBlock(null);
            coreButton.OnRightClicked += HandleRightClicked;
        }
    }

    void Start(){
        ApplySize(blockSize);
    }

    [Button("Initialize Size", EButtonEnableMode.Editor)]
    void InitSize(){
        if(baseArea == null) baseArea = GetComponent<UIBlock2D>();
        if(tmp == null) tmp = GetComponentInChildren<TextMeshPro>();

        if(baseArea == null || tmp == null){
            Debug.LogWarning($"{name}: cannot initialize size, baseArea or tmp is missing.", this);
            return;
        }

        originalBlockSize = baseArea.Size.X.Value;
        originalTextSize = tmp.fontSize;

        textSizeRatio = originalBlockSize > 0f ? originalTextSize / originalBlockSize : 0.5f;
        blockSize = originalBlockSize;

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
    }

    void OnEnable(){
        if(coreButton != null){
            coreButton.OnClicked += HandleClicked;
            coreButton.OnHover.AddListener(HandleHoverEnter);
            coreButton.OnUnhover.AddListener(HandleHoverExit);
        }

        if(needsVisualRefresh){
            ApplyVisuals();
            needsVisualRefresh = false;
        }
    }

    void OnDisable(){
        if(coreButton != null){
            coreButton.OnClicked -= HandleClicked;
            coreButton.OnHover.RemoveListener(HandleHoverEnter);
            coreButton.OnUnhover.RemoveListener(HandleHoverExit);
        }

        if(ItemTooltipUI.Instance != null && ItemTooltipUI.Instance.IsVisible)
            ItemTooltipUI.Instance.Hide();
    }

    void OnDestroy(){
        if(coreButton != null) coreButton.OnRightClicked -= HandleRightClicked;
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
            case SlotType.Inventory:   showItemName = false; break;
            case SlotType.FlexHotbar:  showItemName = false; break;
            case SlotType.ToolHotbar:  showItemName = false; break;
            case SlotType.PetHotbar:   showItemName = false; break;
            case SlotType.Brewing:     showItemName = false; break;
            case SlotType.ShrineOffer: showItemName = true;  break;
            case SlotType.Ingredient:  showItemName = true;  break;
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

        if(slotView.itemNameText != null) slotView.itemNameText.Text = showItemName && itemData != null ? itemData.itemName : "";
        if(slotView.itemIcon != null) slotView.itemIcon.SetImage(itemData != null ? itemData.itemIcon : nullSprite);

        if(!IsHotbar && slotView.itemBlock != null) slotView.itemBlock.Color = itemData != null ? GetCategoryColor(itemData.category) : Color.white;

        if(slotView.itemCountText != null){
            if(!string.IsNullOrEmpty(overrideCountText)) slotView.itemCountText.Text = overrideCountText;
            else if(saveData != null) slotView.itemCountText.Text = saveData.quantity.ToString();
            else slotView.itemCountText.Text = "";
        }

        if(qtyBlock != null) qtyBlock.SetActive(ShouldShowCountBlock());

        return true;
    }

    bool ShouldShowCountBlock(){
        if(qtyBlock == null) return false;

        if(countVisibility == CountVisibility.Never) return false;
        if(countVisibility == CountVisibility.Always) return itemData != null;

        if(itemData == null) return false;

        if(type == SlotType.Inventory || IsHotbar){
            if(itemData.category == ItemCategory.Tools) return false;
            if(itemData.category == ItemCategory.Special) return false;
        }

        return true;
    }

    public void SetCountVisibility(CountVisibility visibility){
        countVisibility = visibility;
        if(Application.isPlaying) TryApplyVisuals();
    }

    void HandleHoverEnter(){
        if(showItemName) return;
        if(itemData == null) return;
        if(ItemTooltipUI.Instance == null) return;
        ItemTooltipUI.Instance.Show(itemData.itemName);
    }

    void HandleHoverExit(){
        if(ItemTooltipUI.Instance != null) ItemTooltipUI.Instance.Hide();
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
        switch(type){
            case SlotType.Inventory:
            case SlotType.FlexHotbar:
            case SlotType.ToolHotbar:
            case SlotType.PetHotbar:
                if(InventoryUI.Instance != null) InventoryUI.Instance.HandleInventorySlotClicked(this);
                break;

            case SlotType.Brewing:
                if(itemData != null && BrewingUI.Instance != null) BrewingUI.Instance.OnRecipeClicked(itemData);
                break;

            case SlotType.ShrineOffer:
                if(ShrineUI.Instance != null) ShrineUI.Instance.OnOfferClicked(this);
                break;

            case SlotType.Ingredient:
                break;
        }
    }

    void HandleRightClicked(){
        if(!IsFlexHotbar) return;
        if(InventoryDragManager.Instance != null && InventoryDragManager.Instance.HasGhost) return;
        if(InventoryUI.Instance == null) return;

        InventoryUI.Instance.RemoveHotbarSlot(this);
    }

    public void SetCountText(string text){
        overrideCountText = text;
        if(Application.isPlaying) TryApplyVisuals();
    }

    [Button("Apply Size")]
    void ApplySizeFromButton() => ApplySize(blockSize);

    public void SetBlockSize(float value){
        blockSize = Mathf.Max(1f, value);
        ApplySize(blockSize);

#if UNITY_EDITOR
        if(!Application.isPlaying){
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif
    }

    void ApplySize(float value){
        if(baseArea == null || tmp == null) return;

        float clamped = Mathf.Max(1f, value);
        float ratio = textSizeRatio > 0f ? textSizeRatio : 0.5f;

        baseArea.Size.X.Value = clamped;
        tmp.fontSize = clamped * ratio;
    }

    public void ShowCountBlock(bool value){
        if(qtyBlock != null) qtyBlock.SetActive(value);
    }

    [Button("AUTO INIT ITEM VIEW")]
    void InitItemView(){
        SlotItemView slotView = itemView.Visuals as SlotItemView;
        slotView.itemBlock = transform.GetChild(0).GetComponent<UIBlock2D>();
        slotView.itemIcon = slotView.itemBlock.GetChild(0).GetComponent<UIBlock2D>();
        slotView.qtyBlock = slotView.itemBlock.GetChild(1).gameObject;
        slotView.itemCountText = qtyBlock.transform.GetChild(0).GetComponent<TextBlock>();
        slotView.itemNameText = transform.GetChild(1).GetComponent<TextBlock>();
    }
}