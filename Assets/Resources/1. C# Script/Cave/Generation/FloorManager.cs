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
    [SerializeField] private GameObject stairsPrefab;
    [SerializeField] private Tilemap wallTilemap;
    [SerializeField] private TileBase wallTile;
    [SerializeField] private Transform gridTransform;

    [Header("QUICK DEBUG")]
    [SerializeField] private bool generateOnStart;
    [ReadOnly] public int currentDepth;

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

        Vector2 worldOrigin = gridTransform != null ? (Vector2)gridTransform.position : Vector2.zero;

        FloorGenerator generator = currentFloor.AddComponent<FloorGenerator>();
        generator.Generate(config, player, wallTilemap, wallTile, stairsPrefab, worldOrigin);
    }

    FloorConfig GetConfigForDepth(int depth){
        if(depth - 1 < floorConfigs.Length) return floorConfigs[depth - 1];
        return floorConfigs[floorConfigs.Length - 1];
    }
}