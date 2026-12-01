using UnityEngine;
using NaughtyAttributes;

public enum FarmTileState { Raw, Tilled, Planted, Growing, Ready }

[RequireComponent(typeof(Collider))]
public class FarmTile : MonoBehaviour
{
    [Header("MATERIALS")]
    [SerializeField] private Material rawMaterial;
    [SerializeField] private Material tilledMaterial;
    [SerializeField] private Material tilledWetMaterial;

    [Header("SETTINGS")]
    [SerializeField] private int witherThreshold = 3;
    public int WitherThreshold => witherThreshold;

    [Header("HARVEST DROP")]
    [SerializeField] private float scatterRadius = 0.3f;
    [SerializeField] private float spawnHeight = 0.5f;

    [Header("QUICK DEBUG")]
    [ReadOnly] public FarmTileState state;
    [ReadOnly] public CropData crop;
    [ReadOnly] public int currentStage;
    [ReadOnly] public int daysInCurrentStage;
    [ReadOnly] public int daysWithoutWater;
    [ReadOnly] public bool isWatered;

    [Header("REFERENCES")]
    [SerializeField] private MeshRenderer tileRenderer;
    [SerializeField] private MeshRenderer cropRenderer;

    void Awake(){
        tileRenderer ??= GetComponent<MeshRenderer>();
    }

    void Start() => RefreshVisual();

    #region INTERACTION
    void OnMouseEnter(){
        if(FarmTileUI.Instance != null) FarmTileUI.Instance.Show(this);
    }

    void OnMouseExit(){
        if(FarmTileUI.Instance != null) FarmTileUI.Instance.Hide();
    }

    void OnMouseDown(){
        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen) return;
        if(!IsMouseOverTile()) return;

        ItemData tool = InventoryUI.Instance.ActiveTool;
        ItemData flex = InventoryUI.Instance.ActiveFlexible;

        HandleInteraction(tool, flex);
    }

    bool IsMouseOverTile(){
        if(UnityEngine.InputSystem.Mouse.current == null || Camera.main == null) return false;

        Ray ray = Camera.main.ScreenPointToRay(UnityEngine.InputSystem.Mouse.current.position.ReadValue());
        if(!Physics.Raycast(ray, out RaycastHit hit, 100f)) return false;

        return hit.collider != null && hit.collider.gameObject == gameObject;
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
    }

    public void Water(){
        if(state != FarmTileState.Planted && state != FarmTileState.Growing) return;
        if(isWatered) return;

        isWatered = true;
        daysWithoutWater = 0;
        RefreshVisual();
    }

    public void Harvest(){
        if(state != FarmTileState.Ready) return;
        if(crop == null) return;

        int yield = Random.Range(crop.harvestYieldMin, crop.harvestYieldMax + 1);
        SpawnPickup(crop.harvestItem, yield, transform.position);

        crop = null;
        currentStage = 0;
        daysInCurrentStage = 0;
        daysWithoutWater = 0;
        isWatered = false;
        state = FarmTileState.Raw;
        RefreshVisual();
    }

    void SpawnPickup(ItemData item, int amount, Vector3 origin){
        if(item == null) return;

        GameObject prefab = GameAssets.Instance != null ? GameAssets.Instance.pickupPrefab : null;

        if(prefab == null){
            if(InventoryManager.Instance != null) InventoryManager.Instance.AddItem(item.itemName, amount);
            return;
        }

        Vector2 offset = Random.insideUnitCircle * scatterRadius;
        Vector3 spawnPos = origin + new Vector3(offset.x, spawnHeight, offset.y);

        GameObject obj = Instantiate(prefab, spawnPos, Quaternion.identity);
        if(obj.TryGetComponent<ItemPickup>(out ItemPickup comp)) comp.Setup(item, amount);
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
            tileRenderer.sharedMaterial = state switch{
                FarmTileState.Raw => rawMaterial,
                _ => isWatered ? tilledWetMaterial : tilledMaterial
            };
        }

        if(cropRenderer != null){
            if(crop != null && state != FarmTileState.Tilled && state != FarmTileState.Raw){
                var mats = crop.stageMaterials;
                if(mats != null && mats.Length > 0)
                    cropRenderer.sharedMaterial = mats[Mathf.Clamp(currentStage, 0, crop.MaxStage)];
                cropRenderer.enabled = true;
            }
            else{
                cropRenderer.enabled = false;
            }
        }

        if(FarmTileUI.Instance != null) FarmTileUI.Instance.RefreshIfShowing(this);
    }
    #endregion
}