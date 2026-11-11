using UnityEngine;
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
    public int[] daysPerStage;

    [Header("HARVEST")]
    public int harvestYieldMin = 1;
    public int harvestYieldMax = 3;

    public int StageCount => stageMaterials.Length;
    public int MaxStage => stageMaterials.Length - 1;
}