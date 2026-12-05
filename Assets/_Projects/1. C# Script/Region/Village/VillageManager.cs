using UnityEngine;

public class VillageManager : MonoBehaviour
{
    public static VillageManager Instance {get; private set;}

    [Header("REFERENCES")]
    [SerializeField] private bool showDebug;

    void Awake(){
        if(Instance == null) Instance = this;
        else{ 
            Destroy(gameObject); 
            return; 
        }
    }

    public void HandleVillage(){
        if(CameraController.Instance.OrbitalCamera == null){
            if(showDebug) Debug.LogWarning("VillageManager: CameraController.Instance.OrbitalCamera is not assigned.");
            return;
        }

        CameraController.Instance.OrbitalCamera.ResetToDefault();
        CameraController.Instance.OrbitalCamera.SetOrbitFrozen(false);
    }
}