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

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool isVisible;
    [ReadOnly] public string currentTitle;
    [ReadOnly] public string currentSubTitle;

    private FarmTile currentTile;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        Hide();
    }

    void LateUpdate(){
        if(!isVisible) return;

        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen){
            Hide();
            return;
        }

        if(currentTile == null){
            Hide();
            return;
        }
    }

    public void Show(FarmTile tile){
        if(tile == null) return;
        if(PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen) return;
        if(rootBlock == null || iconBlock == null || titleText == null || subTitleText == null) return;

        currentTile = tile;
        isVisible = true;
        if(rootBlock != null) panelAnimator.ShowTarget();
        ApplyContent(tile);
    }

    public void RefreshIfShowing(FarmTile tile){
        if(!isVisible) return;
        if(tile == null) return;
        if(currentTile != tile) return;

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
        isVisible = false;
        currentTile = null;
        if(rootBlock != null) panelAnimator.ShowOriginal();
    }

    Sprite ResolveIcon(FarmTile tile){
        if(tile.crop == null) return noCropSprite;
        if(tile.state == FarmTileState.Ready) return tile.crop.harvestItem != null ? tile.crop.harvestItem.itemIcon : noCropSprite;
        return tile.crop.seedItem != null ? tile.crop.seedItem.itemIcon : noCropSprite;
    }

    string BuildTitle(FarmTile tile) => $"Status: {ResolveStatusLabel(tile)}";
    string ResolveStatusLabel(FarmTile tile){
        switch(tile.state){
            case FarmTileState.Raw: return "Raw Soil";
            case FarmTileState.Tilled: return "Tilled";
            case FarmTileState.Planted:
            case FarmTileState.Growing:
                return tile.crop != null ? $"Growing {tile.crop.cropName}" : "Growing";
            case FarmTileState.Ready: return "Ready";
            default: return "Unknown";
        }
    }

    string BuildSubTitle(FarmTile tile){
        switch(tile.state){
            case FarmTileState.Raw:
                return "Hoe to till";
            case FarmTileState.Tilled:
                return tile.isWatered ? "Watered" : "Plant a seed";
            case FarmTileState.Planted:
            case FarmTileState.Growing:{
                if(tile.crop == null) return "No crop";
                int required = tile.crop.daysPerStage[Mathf.Min(tile.currentStage, tile.crop.daysPerStage.Length - 1)];
                string water = tile.isWatered ? "Watered" : "Needs Water";
                string line = $"Stage {tile.currentStage + 1}/{tile.crop.StageCount} · {tile.daysInCurrentStage}/{required}d · {water}";
                if(tile.daysWithoutWater > 0) line += $" · Withering in {tile.WitherThreshold - tile.daysWithoutWater}d";
                return line;
            }
            case FarmTileState.Ready:
                return tile.crop != null
                    ? $"{tile.crop.cropName} · Harvest {tile.crop.harvestYieldMin}–{tile.crop.harvestYieldMax}"
                    : "Ready to harvest";
            default:
                return "";
        }
    }
}