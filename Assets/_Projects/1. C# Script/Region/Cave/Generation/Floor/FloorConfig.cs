using UnityEngine;
using NaughtyAttributes;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Floor Config", menuName = "Procedural/Floor Config")]
public class FloorConfig : ScriptableObject
{
    [Header("FLOOR")]
    public int floorNumber;
    public Vector2Int floorSize = new Vector2Int(50, 50);
    public float floorHeight = 1f;

    [Header("TEXTURE")]
    public float floorTextureScale = 1f;
    public float wallTextureScale = 1f;

    [Header("DECALS")]
    public int tilesPerDecal = 20;
    public int cellSize = 4;
    public int minFloorDecals = 4;
    public List<GameObject> decalPrefabs = new List<GameObject>();

    [Header("WALL TOP DECALS")]
    public int wallTilesPerDecal = 30;
    public int minWallTopDecals = 0;
    public List<GameObject> wallTopDecalPrefabs = new List<GameObject>();

    [Header("ROOMS")]
    public IntRange roomCount = new IntRange(6, 10);
    public IntRange roomWidth = new IntRange(6, 12);
    public IntRange roomHeight = new IntRange(6, 12);
    public int roomPadding = 2;

    [Header("SPECIAL ROOMS")]
    public IntRange specialRoomCount = new IntRange(0, 2);
    public List<WeightedSpecialRoom> specialRoomPool = new List<WeightedSpecialRoom>();
    public RoomData stairsRoom;

    [Header("CORRIDORS")]
    [Min(1)] public int corridorWidth = 2;
    public IntRange extraCorridorEdges = new IntRange(1, 2);
    public IntRange deadEndCount = new IntRange(3, 6);
    public IntRange alcoveCount = new IntRange(4, 8);

    [Header("BIOMES")]
    public IntRange biomeSeedCount = new IntRange(2, 4);
    public List<WeightedBiome> biomes = new List<WeightedBiome>();

    [Header("MINERALS")]
    public IntRange mineralVeinCount = new IntRange(10, 15);
    public IntRange veinSize = new IntRange(4, 16);
    public List<WeightedMineral> mineralTypes = new List<WeightedMineral>();

    [Header("ENEMIES")]
    public IntRange enemyCount = new IntRange(5, 8);
    public float safeZoneRadius = 8f;
    public List<WeightedEnemy> enemyTypes = new List<WeightedEnemy>();

    [Header("DECOR")]
    public IntRange decorCount = new IntRange(10, 20);
    public List<GameObject> decorPrefabs = new List<GameObject>();

    [Header("DIFFICULTY")]
    public float difficultyMultiplier = 1f;
    public float yieldMultiplier = 1f;

    void OnValidate(){
        ValidateRange(roomCount, nameof(roomCount));
        ValidateRange(roomWidth, nameof(roomWidth));
        ValidateRange(roomHeight, nameof(roomHeight));
        ValidateRange(specialRoomCount, nameof(specialRoomCount));
        ValidateRange(extraCorridorEdges, nameof(extraCorridorEdges));
        ValidateRange(deadEndCount, nameof(deadEndCount));
        ValidateRange(alcoveCount, nameof(alcoveCount));
        ValidateRange(biomeSeedCount, nameof(biomeSeedCount));
        ValidateRange(mineralVeinCount, nameof(mineralVeinCount));
        ValidateRange(veinSize, nameof(veinSize));
        ValidateRange(enemyCount, nameof(enemyCount));
        ValidateRange(decorCount, nameof(decorCount));
    }

    void ValidateRange(IntRange range, string fieldName){
        if(range.min > range.max)
            Debug.LogWarning($"[{name}] {fieldName}: min ({range.min}) > max ({range.max})");
    }
}

[System.Serializable]
public struct IntRange
{
    public int min;
    public int max;

    public IntRange(int min, int max){
        this.min = min;
        this.max = max;
    }

    public int Roll(){
        if(max < min) return min;
        return Random.Range(min, max + 1);
    }

    public float RollFloat(){
        if(max < min) return min;
        return Random.Range((float)min, (float)max);
    }
}

[System.Serializable]
public class WeightedMineral
{
    public MineralData mineral;
    [Min(0)] public int weight = 1;
}

[System.Serializable]
public class WeightedBiome
{
    public BiomeData biome;
    [Min(0)] public int weight = 1;
}

[System.Serializable]
public class WeightedEnemy
{
    public EnemyData enemy;
    [Min(0)] public int weight = 1;
}

[System.Serializable]
public class WeightedSpecialRoom
{
    public RoomData room;
    [Min(0)] public int weight = 1;
}