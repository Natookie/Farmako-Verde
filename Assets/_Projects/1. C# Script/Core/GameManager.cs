using UnityEngine;
using UnityEngine.InputSystem;
using NaughtyAttributes;
using Unity.Cinemachine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance {get; private set;}

    [Header("CURSOR")]
    [SerializeField] private bool hideCursorWhenNoPanel = true;

    [Header("MISC")]
    [ReadOnly] public int bicol;
    [ReadOnly] public string region;

    [Header("REFERENCES")]
    [SerializeField] private HUDUI hudUI;
    [SerializeField] private GameObject player;
    [SerializeField] private CinemachineOrbitalFollow camFoll;

    private bool lastPanelOpenState;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        lastPanelOpenState = false;
        // ApplyCursorState(false);
    }

    void Start(){
        bool loaded = false;
        if(SaveManager.Instance != null) loaded = SaveManager.Instance.LoadGame();
        if(QuestManager.Instance != null){
            // if(!loaded) return;
            QuestManager.Instance.StartAutoQuests();
        }
    }

    void Update(){
        // UpdateCursorState();
        UpdateCameraState();
    }

    void UpdateCursorState(){
        bool panelOpen = PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen;
        if(panelOpen == lastPanelOpenState) return;
        lastPanelOpenState = panelOpen;
        ApplyCursorState(panelOpen);
    }

    void UpdateCameraState(){
        if(camFoll == null) return;

        bool panelOpen = PanelManager.Instance != null && PanelManager.Instance.IsAnyPanelOpen;
        camFoll.enabled = !panelOpen;
    }

    void ApplyCursorState(bool panelOpen){
        if(!hideCursorWhenNoPanel) return;

        bool locked = !panelOpen;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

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