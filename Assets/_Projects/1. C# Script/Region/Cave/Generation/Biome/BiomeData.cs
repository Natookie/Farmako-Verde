using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Biome Data", menuName = "Procedural/Biome Data")]
public class BiomeData : ScriptableObject
{
    [Header("IDENTITY")]
    public string biomeName;

    [Header("VISUALS")]
    public Material floorMaterial;
    public Material wallMaterial;

    [Header("DECOR")]
    public List<GameObject> decorPrefabs = new List<GameObject>();

    [Header("DECALS")]
    public List<GameObject> decalPrefabs = new List<GameObject>();
    public List<GameObject> wallTopDecalPrefabs = new List<GameObject>();

    [Header("MINERALS (optional override)")]
    public bool overrideMinerals = false;
    public List<WeightedMineral> mineralTypes = new List<WeightedMineral>();
}