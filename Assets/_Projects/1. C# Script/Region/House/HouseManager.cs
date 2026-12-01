using UnityEngine;

public class HouseManager : MonoBehaviour
{
    public static HouseManager Instance {get; private set;}

    [Header("REFERENCES")]
    [SerializeField] private CinemachineMouseDeadZone cameraControl;
    [SerializeField] private bool showDebug;

    void Awake(){
        if(Instance == null) Instance = this;
        else{ 
            Destroy(gameObject); 
            return; 
        }
    }

    public void HandleHouse(){
        if(cameraControl == null){
            if(showDebug) Debug.LogWarning("HouseManager: cameraControl is not assigned.");
            return;
        }

        cameraControl.ResetToDefault();
        cameraControl.SetOrbitFrozen(true);
    }
}