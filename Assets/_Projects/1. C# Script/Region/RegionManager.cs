using UnityEngine;
using NaughtyAttributes;
using System;

[Serializable]
public class RegionData
{
    public GameObject region;
    public Transform spawnPoint;

    public string Name => region != null ? region.name : string.Empty;
}

public class RegionManager : MonoBehaviour
{
    public static RegionManager Instance {get; private set;}

    [SerializeField] private RegionData[] regions;
    public RegionData[] Regions => regions;

    public string CurrentRegion { get; private set; }

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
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

                switch(dest){
                    case "cave":
                        if(!wasActive){
                            if(CaveRunStats.Instance != null) CaveRunStats.Instance.ResetRun();
                            if(FloorManager.Instance != null) FloorManager.Instance.ResetRun();
                        }
                        FloorManager.Instance.GenerateFloor();
                        break;
                    case "village": VillageManager.Instance.HandleVillage(); break;
                    case "house": HouseManager.Instance.HandleHouse(); break;
                }

                continue;
            }
            entry.region.SetActive(false);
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