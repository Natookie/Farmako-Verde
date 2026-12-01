using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Room Data", menuName = "Procedural/Room Data")]
public class RoomData : ScriptableObject
{
    [Header("IDENTITY")]
    public string roomName;

    [Header("SIZE")]
    public int width = 10;
    public int height = 10;

    [Header("VISUALS")]
    public Material outlineMaterial;
    public Material floorMaterial;
    public Material doorwayMaterial;

    [Header("PREFAB PALETTE")]
    public List<GameObject> prefabPalette = new List<GameObject>();

    [Header("INTERACTABLES")]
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