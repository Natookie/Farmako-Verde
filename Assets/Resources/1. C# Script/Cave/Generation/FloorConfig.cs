using UnityEngine;
using NaughtyAttributes;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Floor Config", menuName = "Procedural/Floor Config")]
public class FloorConfig : ScriptableObject
{
    [Header("FLOOR")]
    public int floorNumber;
    public Vector2Int floorSize = new Vector2Int(50, 50);

    [Header("ROOMS")]
    public int roomCountMin = 6;
    public int roomCountMax = 10;
    public Vector2Int roomSizeMin = new Vector2Int(6, 6);
    public Vector2Int roomSizeMax = new Vector2Int(12, 12);
    public int roomPadding = 2;

    [Header("CORRIDORS")]
    [Min(1)] public int corridorWidth = 2;

    [Header("MINERALS")]
    public int mineralVeinCountMin = 10;
    public int mineralVeinCountMax = 15;
    public Vector2Int veinSizeMin = new Vector2Int(2, 2);
    public Vector2Int veinSizeMax = new Vector2Int(4, 4);
    public List<WeightedMineral> mineralTypes = new List<WeightedMineral>();

    [Header("ENEMIES")]
    public int enemyCountMin = 5;
    public int enemyCountMax = 8;
    public float safeZoneRadius = 8f;
    public List<WeightedEnemy> enemyTypes = new List<WeightedEnemy>();

    [Header("DECOR")]
    public int decorCountMin = 10;
    public int decorCountMax = 20;
    public List<GameObject> decorPrefabs = new List<GameObject>();

    [Header("DIFFICULTY")]
    public float difficultyMultiplier = 1f;
    public float yieldMultiplier = 1f;
}

[System.Serializable]
public class WeightedMineral
{
    public ItemData mineral;
    [Min(0)] public int weight = 1;
}

[System.Serializable]
public class WeightedEnemy
{
    public EnemyData enemy;
    [Min(0)] public int weight = 1;
}