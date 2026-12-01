using UnityEngine;

public class VillageManager : MonoBehaviour
{
    public static VillageManager Instance {get; private set;}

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

    public void HandleVillage(){
        if(cameraControl == null){
            if(showDebug) Debug.LogWarning("VillageManager: cameraControl is not assigned.");
            return;
        }

        cameraControl.ResetToDefault();
        cameraControl.SetOrbitFrozen(false);
    }
}