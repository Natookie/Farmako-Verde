using UnityEngine;
using NaughtyAttributes;

public enum FarmTileState { Raw, Tilled, Planted, Growing, Ready }

public class FarmTile : MonoBehaviour
{
    [Header("SPRITES")]
    [SerializeField] private Sprite rawSprite;
    [SerializeField] private Sprite tilledSprite;
    [SerializeField] private Sprite tilledWetSprite;

    [Header("SETTINGS")]
    [SerializeField] private int witherThreshold = 3;

    [Header("QUICK DEBUG")]
    [ReadOnly] public FarmTileState state;
    [ReadOnly] public CropData crop;
    [ReadOnly] public int currentStage;
    [ReadOnly] public int daysInCurrentStage;
    [ReadOnly] public int daysWithoutWater;
    [ReadOnly] public bool isWatered;

    [Header("REFERENCES")]
    [SerializeField] private SpriteRenderer tileRenderer;
    [SerializeField] private SpriteRenderer cropRenderer;

    void Awake(){
        tileRenderer ??= GetComponent<SpriteRenderer>();
    }

    void Start() => RefreshVisual();

    #region INTERACTION
    void OnMouseDown(){
        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen) return;

        ItemData tool = InventoryUI.Instance.ActiveTool;
        ItemData flex = InventoryUI.Instance.ActiveFlexible;

        HandleInteraction(tool, flex);
    }

    void HandleInteraction(ItemData tool, ItemData flex){
        if(tool != null && tool.toolType == ToolType.Hoe){
            if(state == FarmTileState.Raw){
                Till();
                return;
            }
            if(state == FarmTileState.Ready){
                Harvest();
                return;
            }
        }

        if(tool != null && tool.toolType == ToolType.WateringCan){
            Water();
            return;
        }

        if(flex != null && flex.cropData != null){
            if(state == FarmTileState.Tilled){
                Plant(flex.cropData);
                InventoryManager.Instance.RemoveItem(flex.itemName, 1);
            }
        }
    }
    #endregion

    #region ACTIONS
    public void Till(){
        if(state != FarmTileState.Raw) return;
        state = FarmTileState.Tilled;
        RefreshVisual();

        Debug.Log("till");
    }

    public void Plant(CropData cropData){
        if(state != FarmTileState.Tilled) return;
        if(cropData == null) return;

        crop = cropData;
        currentStage = 0;
        daysInCurrentStage = 0;
        daysWithoutWater = 0;
        isWatered = false;
        state = FarmTileState.Planted;
        RefreshVisual();

        Debug.Log("plant");
    }

    public void Water(){
        if(state != FarmTileState.Planted && state != FarmTileState.Growing) return;
        if(isWatered) return;

        isWatered = true;
        daysWithoutWater = 0;
        RefreshVisual();

        Debug.Log("water");
    }

    public void Harvest(){
        if(state != FarmTileState.Ready) return;
        if(crop == null) return;

        int yield = Random.Range(crop.harvestYieldMin, crop.harvestYieldMax + 1);
        Debug.Log(yield);
        InventoryManager.Instance.AddItem(crop.harvestItem.itemName, yield);

        crop = null;
        currentStage = 0;
        daysInCurrentStage = 0;
        daysWithoutWater = 0;
        isWatered = false;
        state = FarmTileState.Tilled;
        RefreshVisual();

        Debug.Log("harvest");
    }
    #endregion

    #region DAY CYCLE
    public void OnNewDay(){
        switch(state){
            case FarmTileState.Raw: break;
            case FarmTileState.Tilled:
                if(crop == null) state = FarmTileState.Raw;
                break;
            case FarmTileState.Planted:
            case FarmTileState.Growing:
                if(isWatered) AdvanceGrowth();
                else{
                    daysWithoutWater++;
                    if(daysWithoutWater >= witherThreshold) Wither();
                }
                break;
            case FarmTileState.Ready: break;
        }

        isWatered = false;
        RefreshVisual();
    }

    void AdvanceGrowth(){
        if(crop == null) return;

        daysInCurrentStage++;
        int required = crop.daysPerStage[Mathf.Min(currentStage, crop.daysPerStage.Length - 1)];

        if(daysInCurrentStage >= required){
            daysInCurrentStage = 0;
            currentStage++;

            if(currentStage >= crop.StageCount){
                currentStage = crop.MaxStage;
                state = FarmTileState.Ready;
            }
            else state = FarmTileState.Growing;
        }

        Debug.Log("Grow");
    }

    void Wither(){
        crop = null;
        currentStage = 0;
        daysInCurrentStage = 0;
        daysWithoutWater = 0;
        isWatered = false;
        state = FarmTileState.Raw;
    }
    #endregion

    #region VISUALS
    void RefreshVisual(){
        if(tileRenderer != null){
            tileRenderer.sprite = state switch{
                FarmTileState.Raw => rawSprite,
                _ => isWatered ? tilledWetSprite : tilledSprite
            };
        }

        if(cropRenderer != null){
            if(crop != null && state != FarmTileState.Tilled && state != FarmTileState.Raw)
                cropRenderer.sprite = crop.stageSprites[Mathf.Clamp(currentStage, 0, crop.MaxStage)];
            else cropRenderer.sprite = null;
        }
    }
    #endregion
}