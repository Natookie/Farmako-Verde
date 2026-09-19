using UnityEngine;
using UnityEngine.InputSystem;
using NaughtyAttributes;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance {get; private set;}

    [Header("CURRENCY")]
    [ReadOnly] public int bicol;

    [Header("DAY")]
    [ReadOnly] public int currentDay = 1;
    [ReadOnly] public string region;

    [Header("REFERENCES")]
    [SerializeField] private HUDUI hudUI;
    [SerializeField] private GameObject player;

    private FarmTile[] farmTiles;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Start(){
        farmTiles = FindObjectsByType<FarmTile>(FindObjectsSortMode.None);

        SaveManager.Instance.LoadGame();
    }

    void Update(){
        if(Keyboard.current.pKey.wasPressedThisFrame) AdvanceDay();
    }

    #region DAY
    [Button("Advance Day", EButtonEnableMode.Playmode)]
    public void AdvanceDay(){
        currentDay++;

        foreach(FarmTile tile in farmTiles) if(tile != null) tile.OnNewDay();
        Debug.Log($"Day {currentDay} started.");
    }
    #endregion

    #region CURRENCY
    public void SetBicol(int value){
        bicol = value;
        hudUI.UpdateCurrency(bicol);
    }

    public void AddBicol(int value) => hudUI.UpdateCurrency(bicol += value);
    #endregion

    #region PLAYER
    public void ResetPlayerPos() => player.transform.position = Vector2.zero;
    public void SetRegion(string name) => region = name;
    #endregion

    public GameObject Player => player;
}