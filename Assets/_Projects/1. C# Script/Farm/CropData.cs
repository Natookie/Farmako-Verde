using UnityEngine;
using UnityEngine.Serialization;
using NaughtyAttributes;

[CreateAssetMenu(fileName = "Crop Data", menuName = "Farming/Crop Data")]
public class CropData : ScriptableObject
{
    [Header("IDENTITY")]
    public string cropName;
    public ItemData seedItem;
    public ItemData harvestItem;

    [Header("GROWTH")]
    public Material[] stageMaterials;
    [FormerlySerializedAs("daysPerStage")]
    public int[] minutesPerStage;

    [Header("HARVEST")]
    public int harvestYieldMin = 1;
    public int harvestYieldMax = 3;

    public int StageCount => stageMaterials != null ? stageMaterials.Length : 0;
    public int MaxStage => StageCount - 1;

    public int GetMinutesForStage(int stage){
        if(minutesPerStage == null || minutesPerStage.Length == 0) return 0;
        return minutesPerStage[Mathf.Clamp(stage, 0, minutesPerStage.Length - 1)];
    }
}