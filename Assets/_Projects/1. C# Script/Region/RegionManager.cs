using UnityEngine;
using NaughtyAttributes;
using System;
using System.Collections.Generic;

[Serializable]
public class RegionData
{
    public GameObject region;
    public Transform spawnPoint;

    [Header("CAMERA")]
    public bool resetCameraOnEnter = true;
    public bool freezeOrbit = false;
    public bool useOcclusion = true;
    public Vector3 targetOffset = Vector3.zero;

    [Header("REGION OBJECTS")]
    public GameObject[] objectsToEnableInRegion;

    public string Name => region != null ? region.name : string.Empty;
}

public class RegionManager : MonoBehaviour
{
    public static RegionManager Instance {get; private set;}

    [SerializeField] private RegionData[] regions;
    public RegionData[] Regions => regions;

    public string CurrentRegion { get; private set; }

    private bool pendingCameraReset;
    private bool pendingFreeze;
    private bool pendingUseOcclusion;
    private Vector3 pendingTargetOffset;
    private int pendingResetFrames;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Start(){
        for(int i = 0; i < regions.Length; i++) SetRegionObjects(regions[i], false);
        Goto_Village();
    }

    public void GotoRegion(string dest){
        foreach(RegionData entry in regions){
            if(entry == null || entry.region == null) continue;

            if(string.Equals(entry.Name, dest, StringComparison.OrdinalIgnoreCase)){
                bool wasActive = entry.region.activeSelf;
                entry.region.SetActive(true);
                CurrentRegion = entry.Name;

                if(GameManager.Instance){
                    GameManager.Instance.SetRegion(dest);
                    if(entry.spawnPoint != null) GameManager.Instance.Player.transform.position = entry.spawnPoint.position;
                    else GameManager.Instance.ResetPlayerPos();
                }

                QueueRegionCamera(entry);
                SetRegionObjects(entry, true);

                switch(dest){
                    case "cave":
                        if(!wasActive){
                            if(CaveRunStats.Instance != null) CaveRunStats.Instance.ResetRun();
                            if(FloorManager.Instance != null) FloorManager.Instance.ResetRun();
                        }
                        FloorManager.Instance.GenerateFloor();
                        if(QuestManager.Instance != null) QuestManager.Instance.CompleteQuest("quest_go_cave");
                        break;
                }

                continue;
            }
            entry.region.SetActive(false);
            SetRegionObjects(entry, false);
        }
    }

    void QueueRegionCamera(RegionData entry){
        if(!entry.resetCameraOnEnter){
            pendingCameraReset = false;
            pendingResetFrames = 0;
            return;
        }

        pendingCameraReset = true;
        pendingFreeze = entry.freezeOrbit;
        pendingUseOcclusion = entry.useOcclusion;
        pendingTargetOffset = entry.targetOffset;
        pendingResetFrames = 3;
    }

    void LateUpdate(){
        if(!pendingCameraReset) return;

        CameraController cam = CameraController.Instance;
        if(cam == null || cam.OrbitalCamera == null){
            pendingCameraReset = false;
            pendingResetFrames = 0;
            return;
        }

        cam.SetTargetOffsetInstant(pendingTargetOffset);
        cam.OrbitalCamera.ResetToDefault();
        cam.OrbitalCamera.SetOrbitFrozen(pendingFreeze);
        cam.SetOcclusionCulling(pendingUseOcclusion);

        pendingResetFrames--;
        if(pendingResetFrames <= 0){
            pendingCameraReset = false;
            pendingResetFrames = 0;
        }
    }

    void SetRegionObjects(RegionData entry, bool active){
        if(entry == null || entry.objectsToEnableInRegion == null) return;

        for(int i = 0; i < entry.objectsToEnableInRegion.Length; i++){
            GameObject go = entry.objectsToEnableInRegion[i];
            if(go == null) continue;
            if(go.activeSelf != active) go.SetActive(active);
        }
    }

    [Button("Village", EButtonEnableMode.Editor)]
    public void Goto_Village() => GotoRegion("village");
    [Button("FarmLand", EButtonEnableMode.Editor)]
    public void Goto_House() => GotoRegion("house");
    [Button("Cave", EButtonEnableMode.Editor)]
    public void Goto_Cave() => GotoRegion("cave");

    public bool RegionIsActive(string regionName){
        if(string.IsNullOrEmpty(CurrentRegion)) return false;
        return string.Equals(CurrentRegion, regionName, StringComparison.OrdinalIgnoreCase);
    }
}