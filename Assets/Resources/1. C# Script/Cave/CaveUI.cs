using UnityEngine;
using Nova;

public class CaveUI : MonoBehaviour
{
    public static CaveUI Instance {get; private set;}

    [SerializeField] private GameObject CavePanel;

    [Header("STAIR")]
    [SerializeField] private UIBlock2D enterButton;
    [SerializeField] private UIBlock2D exitButton;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        if(enterButton != null) enterButton.AddGestureHandler<Gesture.OnClick>(_ => DelveDeeper());
        if(exitButton != null) exitButton.AddGestureHandler<Gesture.OnClick>(_ => ExitCave());
    }

    void Start() => CavePanel.SetActive(false);

    public void ToggleCavePanel() => CavePanel.SetActive(!CavePanel.activeSelf);
    void DelveDeeper(){
        FloorManager.Instance.GenerateFloor();
        ToggleCavePanel();
    }
    void ExitCave(){
        RegionManager.Instance.Goto_Village();
        ToggleCavePanel();
    }
}