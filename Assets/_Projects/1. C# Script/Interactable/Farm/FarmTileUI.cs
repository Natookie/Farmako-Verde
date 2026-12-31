using UnityEngine;
using Nova;
using NaughtyAttributes;

public class FarmTileUI : MonoBehaviour
{
    public static FarmTileUI Instance {get; private set;}

    [Header("REFERENCES")]
    [SerializeField] private UIBlock2D rootBlock;
    [SerializeField] private UIBlock2D iconBlock;
    [SerializeField] private TextBlock titleText;
    [SerializeField] private TextBlock subTitleText;
    [Space(10)]
    [SerializeField] private PanelAnimator panelAnimator;

    [Header("SETTINGS")]
    [SerializeField] private Sprite noCropSprite;
    [SerializeField] private float hoverDwellSeconds = 1.5f;

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool isVisible;
    [ReadOnly] public string currentTitle;
    [ReadOnly] public string currentSubTitle;

    private FarmTile currentTile;
    private FarmTile pendingTile;
    private float hoverTimer;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        Hide();
    }

    void LateUpdate(){
        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen){
            if(isVisible || pendingTile != null) Hide();
            return;
        }

        if(pendingTile != null){
            hoverTimer -= Time.deltaTime;
            if(hoverTimer <= 0f) PromotePending();
        }

        if(!isVisible) return;

        if(currentTile == null){
            Hide();
            return;
        }

        if(currentTile.state == FarmTileState.Planted || currentTile.state == FarmTileState.Growing)
            RefreshIfShowing(currentTile);
    }

    public void Show(FarmTile tile){
        if(tile == null) return;
        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen) return;
        if(rootBlock == null || iconBlock == null || titleText == null || subTitleText == null) return;

        pendingTile = tile;
        hoverTimer = hoverDwellSeconds;
    }

    public void RefreshIfShowing(FarmTile tile){
        if(!isVisible) return;
        if(tile == null) return;
        if(currentTile != tile) return;

        ApplyContent(tile);
    }

    void PromotePending(){
        FarmTile tile = pendingTile;
        pendingTile = null;

        if(tile == null) return;
        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen) return;
        if(rootBlock == null || iconBlock == null || titleText == null || subTitleText == null) return;

        currentTile = tile;
        isVisible = true;
        if(rootBlock != null) panelAnimator.ShowTarget();
        ApplyContent(tile);
    }

    void ApplyContent(FarmTile tile){
        iconBlock.SetImage(ResolveIcon(tile));
        titleText.Text = BuildTitle(tile);
        subTitleText.Text = BuildSubTitle(tile);

        currentTitle = titleText.Text;
        currentSubTitle = subTitleText.Text;
    }

    public void Hide(){
        pendingTile = null;
        isVisible = false;
        currentTile = null;
        if(rootBlock != null) panelAnimator.ShowOriginal();
    }

    Sprite ResolveIcon(FarmTile tile){
        if(tile.crop == null) return noCropSprite;
        if(tile.state == FarmTileState.Ready) return tile.crop.harvestItem != null ? tile.crop.harvestItem.itemIcon : noCropSprite;
        return tile.crop.seedItem != null ? tile.crop.seedItem.itemIcon : noCropSprite;
    }

    string GetCropName(CropData crop){
        if(crop == null) return "";
        if(crop.harvestItem != null && !string.IsNullOrEmpty(crop.harvestItem.itemName))
            return crop.harvestItem.itemName;
        if(crop.seedItem != null && !string.IsNullOrEmpty(crop.seedItem.itemName))
            return crop.seedItem.itemName;
        return "Crop";
    }

    string BuildTitle(FarmTile tile) => $"Status: {ResolveStatusLabel(tile)}";

    string ResolveStatusLabel(FarmTile tile){
        switch(tile.state){
            case FarmTileState.Raw: return "Raw Soil";
            case FarmTileState.Tilled: return "Tilled";
            case FarmTileState.Planted:
            case FarmTileState.Growing:
                return tile.crop != null ? $"Growing {GetCropName(tile.crop)}" : "Growing";
            case FarmTileState.Ready: return "Ready";
            default: return "Unknown";
        }
    }

    string BuildSubTitle(FarmTile tile){
        switch(tile.state){
            case FarmTileState.Raw:
                return "Hoe to till";
            case FarmTileState.Tilled:
                return "Plant a seed";
            case FarmTileState.Planted:
            case FarmTileState.Growing:
                return BuildGrowingSubtitle(tile);
            case FarmTileState.Ready:
                return tile.crop != null
                    ? $"{GetCropName(tile.crop)} · Harvest {tile.crop.harvestYieldMin}–{tile.crop.harvestYieldMax}"
                    : "Ready to harvest";
            default:
                return "";
        }
    }

    string BuildGrowingSubtitle(FarmTile tile){
        if(tile.crop == null) return "No crop";

        int requiredMinutes = tile.crop.GetMinutesForStage(tile.currentStage);
        string stageLine = $"Stage {tile.currentStage + 1}/{tile.crop.StageCount}";

        if(!tile.isWatered)
            return $"{stageLine} · Needs Water ({requiredMinutes}m)";

        long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long elapsed = now - tile.stageStartUnix;
        long requiredSeconds = requiredMinutes * 60L;
        long remaining = Mathf.Max(0, (int)(requiredSeconds - elapsed));

        string remainingStr = FormatSeconds(remaining);
        return $"{stageLine} · Watered · {remainingStr} left";
    }

    string FormatSeconds(long seconds){
        if(seconds < 0) seconds = 0;
        long m = seconds / 60;
        long s = seconds % 60;
        return $"{m}:{s:00}";
    }
}