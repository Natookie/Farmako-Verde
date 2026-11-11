using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Biome Data", menuName = "Procedural/Biome Data")]
public class BiomeData : ScriptableObject
{
    [Header("IDENTITY")]
    public string biomeName;

    [Header("TILES")]
    public TileBase floorTile;
    public TileBase wallTile;

    [Header("DECOR")]
    public List<GameObject> decorPrefabs = new List<GameObject>();

    [Header("MINERALS (optional override)")]
    public bool overrideMinerals = false;
    public List<WeightedMineral> mineralTypes = new List<WeightedMineral>();
}