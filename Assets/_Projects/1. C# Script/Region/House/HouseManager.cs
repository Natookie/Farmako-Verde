using UnityEngine;

public class HouseManager : MonoBehaviour
{
    public static HouseManager Instance {get; private set;}

    [Header("REFERENCES")]
    [SerializeField] private bool showDebug;

    void Awake(){
        if(Instance == null) Instance = this;
        else{ 
            Destroy(gameObject); 
            return; 
        }
    }

    public void HandleHouse(){
        var cam = CameraController.Instance;
        if(cam == null || cam.OrbitalCamera == null) return;

        cam.SetTargetOffsetInstant(Vector3.zero);
        cam.OrbitalCamera.ResetToDefault();
        cam.OrbitalCamera.SetOrbitFrozen(true);
    }
}