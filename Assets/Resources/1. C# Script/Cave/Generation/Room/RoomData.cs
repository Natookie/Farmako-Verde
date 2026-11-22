using UnityEngine;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Room Data", menuName = "Procedural/Room Data")]
public class RoomData : ScriptableObject
{
    [Header("IDENTITY")]
    public string roomName;

    [Header("SIZE")]
    public int width = 10;
    public int height = 10;

    [Header("TILES")]
    public TileBase outlineTile;
    public TileBase floorTile;
    public TileBase doorwayTile;

    [Header("PREFAB PALETTE")]
    [Tooltip("Prefabs available for grid placement in the inspector.")]
    public List<GameObject> prefabPalette = new List<GameObject>();

    [Header("INTERACTABLES (0,0 = bottom-left)")]
    public List<RoomObjectPlacement> interactables = new List<RoomObjectPlacement>();

    [Header("ENEMIES")]
    public List<RoomEnemySpawn> enemies = new List<RoomEnemySpawn>();

    [Header("FLAGS")]
    public bool blockRandomEnemySpawns = true;
    public bool blockMineralSpawns = true;
}

[System.Serializable]
public class RoomObjectPlacement
{
    public int x;
    public int y;
    public GameObject prefab;
}

[System.Serializable]
public class RoomEnemySpawn
{
    public EnemyData enemy;
    public int count = 1;
}