using UnityEngine;
using NaughtyAttributes;

public class FloorManager : MonoBehaviour
{
    public static FloorManager Instance { get; private set; }

    [Header("REFERENCES")]
    [SerializeField] private FloorConfig[] floorConfigs;
    [SerializeField] private GameObject player;

    [Header("GENERATION ASSETS")]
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
        if(useFixedSeed) currentSeed = fixedSeed;
        else currentSeed = Random.Range(1, int.MaxValue);

        GenerateFloor();
    }

    [Button("Generate Floor", EButtonEnableMode.Playmode)]
    public void GenerateFloor(){
        if(!RegionManager.Instance.RegionIsActive("cave")) return;
        if(currentFloor != null) Destroy(currentFloor);

        currentDepth++;

        if(CaveRunStats.Instance != null)
            CaveRunStats.Instance.SetFloorLevel(currentDepth);

        currentFloor = new GameObject($"Floor_{currentDepth}");
        currentFloor.transform.SetParent(gridTransform, false);

        FloorConfig config = GetConfigForDepth(currentDepth);

        int effectiveSeed = currentSeed + currentDepth * 7919;
        Random.InitState(effectiveSeed);

        Vector3 worldOrigin = gridTransform != null ? gridTransform.position : Vector3.zero;

        FloorGenerator generator = currentFloor.AddComponent<FloorGenerator>();
        generator.Generate(config, player, worldOrigin);

        if(PlayerEffect.Instance != null)
            PlayerEffect.Instance.PlayFloorTransition();
    }

    public void ResetRun(){
        currentDepth = 0;
        if(useFixedSeed) currentSeed = fixedSeed;
        else currentSeed = Random.Range(1, int.MaxValue);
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