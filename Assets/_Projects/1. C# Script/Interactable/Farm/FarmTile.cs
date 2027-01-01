using UnityEngine;
using NaughtyAttributes;

public enum FarmTileState { Raw, Tilled, Planted, Growing, Ready }

[RequireComponent(typeof(Collider))]
public class FarmTile : MonoBehaviour, IInteractable
{
    [Header("MATERIALS")]
    [SerializeField] private Material rawMaterial;
    [SerializeField] private Material tilledMaterial;
    [SerializeField] private Material tilledWetMaterial;

    [Header("HARVEST DROP")]
    [SerializeField] private float scatterRadius = 0.3f;
    [SerializeField] private float spawnHeight = 0.5f;

    [Header("ICONS")]
    [SerializeField] private SpriteRenderer iconRenderer;
    [SerializeField] private Sprite harvestIconSprite;
    [SerializeField] private Sprite needsWaterIconSprite;
    [SerializeField] private float iconPulseSpeed = 2f;
    [SerializeField] private float iconPulseAmount = 0.1f;

    [Header("IDENTITY")]
    [SerializeField] private string tileId;

    [Header("QUICK DEBUG")]
    [ReadOnly] public FarmTileState state;
    [ReadOnly] public CropData crop;
    [ReadOnly] public int currentStage;
    [ReadOnly] public bool isWatered;
    [ReadOnly] public long stageStartUnix;
    [ReadOnly] public float stageProgress01;

    [Header("REFERENCES")]
    [SerializeField] private MeshRenderer tileRenderer;
    [SerializeField] private MeshRenderer cropRenderer;

    public string TileId => tileId;

    private Vector3 iconBaseScale;

    void Awake(){
        tileRenderer ??= GetComponent<MeshRenderer>();
        if(iconRenderer != null) iconBaseScale = iconRenderer.transform.localScale;
    }

    void Start(){
        RefreshVisual();
        if(!string.IsNullOrEmpty(tileId)) FarmManager.Instance?.Register(this);
    }

    void OnDestroy(){
        if(!string.IsNullOrEmpty(tileId)) FarmManager.Instance?.Unregister(this);
    }

    void Update(){
        if(state != FarmTileState.Planted && state != FarmTileState.Growing){
            stageProgress01 = 0f;
            return;
        }

        if(!isWatered){
            stageProgress01 = 0f;
            return;
        }

        int requiredMinutes = crop != null ? crop.GetMinutesForStage(currentStage) : 0;
        if(requiredMinutes <= 0){
            CompleteStage();
            return;
        }

        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long elapsed = now - stageStartUnix;
        long requiredSeconds = requiredMinutes * 60L;

        stageProgress01 = Mathf.Clamp01((float)elapsed / requiredSeconds);

        if(elapsed >= requiredSeconds) CompleteStage();
    }
    public void SetTileId(string id) => tileId = id;

    #region INTERACTION
    void IInteractable.Interact(){
        ItemData tool = InventoryUI.Instance.ActiveTool;
        ItemData flex = InventoryUI.Instance.ActiveFlexible;

        HandleInteraction(tool, flex);
    }

    void IInteractable.OnHoverEnter(){
        if(FarmTileUI.Instance != null) FarmTileUI.Instance.Show(this);
    }

    void IInteractable.OnHoverExit(){
        if(FarmTileUI.Instance != null) FarmTileUI.Instance.Hide();
    }

    string IInteractable.GetPrompt() => "";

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

        if(VfxManager.Instance != null) VfxManager.Instance.PlayTillDust(transform.position);
    }

    public void Plant(CropData cropData){
        if(state != FarmTileState.Tilled) return;
        if(cropData == null) return;

        crop = cropData;
        currentStage = 0;
        isWatered = false;
        stageStartUnix = 0;
        state = FarmTileState.Planted;
        RefreshVisual();

        if(VfxManager.Instance != null) VfxManager.Instance.PlayPlantPuff(transform.position);

        QuestEvents.Planted(cropData);
        if(FarmManager.Instance != null) FarmManager.Instance.NotifyPlanted(this, cropData);
    }

    public void Water(){
        if(state != FarmTileState.Planted && state != FarmTileState.Growing) return;
        if(isWatered) return;

        isWatered = true;
        stageStartUnix = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        RefreshVisual();

        if(VfxManager.Instance != null) VfxManager.Instance.PlayWaterSplash(transform.position);
    }

    public void Harvest(){
        if(state != FarmTileState.Ready) return;
        if(crop == null) return;

        int yield = Random.Range(crop.harvestYieldMin, crop.harvestYieldMax + 1);
        SpawnPickup(crop.harvestItem, yield, transform.position);

        QuestEvents.Harvested(crop.harvestItem, yield);

        if(VfxManager.Instance != null) VfxManager.Instance.PlayHarvestBurst(transform.position);

        crop = null;
        currentStage = 0;
        isWatered = false;
        stageStartUnix = 0;
        stageProgress01 = 0f;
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

    #region GROWTH
    void CompleteStage(){
        if(crop == null){
            ResetToDefault();
            return;
        }

        currentStage++;

        if(currentStage >= crop.StageCount){
            currentStage = crop.MaxStage;
            state = FarmTileState.Ready;
        }
        else state = FarmTileState.Growing;

        isWatered = false;
        stageStartUnix = 0;
        stageProgress01 = 0f;

        RefreshVisual();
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

        RefreshIcons();

        if(FarmTileUI.Instance != null) FarmTileUI.Instance.RefreshIfShowing(this);
    }

    void RefreshIcons(){
        if(iconRenderer == null) return;

        bool showHarvest = state == FarmTileState.Ready && crop != null;
        bool showNeedsWater = (state == FarmTileState.Planted || state == FarmTileState.Growing) && crop != null && !isWatered;

        if(showHarvest){
            iconRenderer.enabled = true;
            iconRenderer.sprite = harvestIconSprite;
            iconRenderer.transform.localScale = iconBaseScale;
            return;
        }

        if(showNeedsWater){
            iconRenderer.enabled = true;
            iconRenderer.sprite = needsWaterIconSprite;
            iconRenderer.transform.localScale = iconBaseScale;
            return;
        }

        iconRenderer.enabled = false;
        iconRenderer.transform.localScale = iconBaseScale;
    }

    void LateUpdate(){
        if(iconRenderer == null || !iconRenderer.enabled) return;
        if(iconRenderer.sprite != needsWaterIconSprite) return;

        float pulse = 1f + Mathf.Sin(Time.time * iconPulseSpeed) * iconPulseAmount;
        iconRenderer.transform.localScale = iconBaseScale * pulse;
    }
    #endregion

    #region SAVE
    public FarmTileSave ToSave(){
        return new FarmTileSave{
            tileId = tileId,
            state = (int)state,
            cropName = crop != null && crop.seedItem != null ? crop.seedItem.itemName : "",
            currentStage = currentStage,
            isWatered = isWatered,
            stageStartUnix = stageStartUnix
        };
    }

    public void FromSave(FarmTileSave save, ItemDatabase items){
        if(save == null){
            ResetToDefault();
            return;
        }

        state = (FarmTileState)save.state;
        currentStage = save.currentStage;
        isWatered = save.isWatered;
        stageStartUnix = save.stageStartUnix;

        crop = null;
        if(!string.IsNullOrEmpty(save.cropName) && items != null){
            ItemData item = items.GetItem(save.cropName);
            if(item != null) crop = item.cropData;
        }

        if(!string.IsNullOrEmpty(save.cropName) && crop == null)
            Debug.LogWarning($"FarmTile.FromSave '{name}' ({tileId}): crop '{save.cropName}' not found in ItemDatabase.");

        RefreshVisual();
    }

    public void ResetToDefault(){
        state = FarmTileState.Raw;
        crop = null;
        currentStage = 0;
        isWatered = false;
        stageStartUnix = 0;
        stageProgress01 = 0f;
        RefreshVisual();
    }
    #endregion
}