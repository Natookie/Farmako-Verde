using UnityEngine;
using UnityEngine.Tilemaps;
using NaughtyAttributes;

public class FloorManager : MonoBehaviour
{
    public static FloorManager Instance { get; private set; }

    [Header("REFERENCES")]
    [SerializeField] private FloorConfig[] floorConfigs;
    [SerializeField] private Transform floorParent;
    [SerializeField] private GameObject player;

    [Header("GENERATION ASSETS")]
    [SerializeField] private Tilemap wallTilemap;
    [SerializeField] private TileBase fallbackWallTile;
    [SerializeField] private Tilemap floorTilemap;
    [SerializeField] private TileBase fallbackFloorTile;
    [SerializeField] private Transform gridTransform;

    [Header("QUICK DEBUG")]
    [SerializeField] private bool generateOnStart;
    [SerializeField] private bool useFixedSeed = false;
    [ShowIf("useFixedSeed")] [SerializeField] private int fixedSeed = 12345;
    [ReadOnly] public int currentDepth;
    [ReadOnly] public int currentSeed;

    private GameObject currentFloor;

    void Awake(){
        if(Instance == null) Instance = this;
        else{ Destroy(gameObject); return; }
    }

    void Start(){
        if(!generateOnStart) return;
        GenerateFloor();
    }

    [Button("Generate Floor", EButtonEnableMode.Playmode)]
    public void GenerateFloor(){
        if(currentFloor != null) Destroy(currentFloor);

        currentDepth++;

        currentFloor = new GameObject($"Floor_{currentDepth}");
        currentFloor.transform.SetParent(floorParent);

        FloorConfig config = GetConfigForDepth(currentDepth);

        // Seed handling
        if(useFixedSeed) currentSeed = fixedSeed;
        else if(currentSeed == 0) currentSeed = Random.Range(1, int.MaxValue);

        Random.InitState(currentSeed);

        Vector2 worldOrigin = gridTransform != null ? (Vector2)gridTransform.position : Vector2.zero;

        FloorGenerator generator = currentFloor.AddComponent<FloorGenerator>();
        generator.Generate(
            config, player,
            wallTilemap, fallbackWallTile,
            floorTilemap, fallbackFloorTile,
            worldOrigin);
    }

    public void SetSeed(int seed){
        currentSeed = seed;
        useFixedSeed = true;
    }

    FloorConfig GetConfigForDepth(int depth){
        if(depth - 1 < floorConfigs.Length) return floorConfigs[depth - 1];
        return floorConfigs[floorConfigs.Length - 1];
    }

    public int CurrentSeed => currentSeed;
    public int CurrentDepth => currentDepth;
}