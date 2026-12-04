using UnityEngine;
using NaughtyAttributes;
using System;

public class RegionManager : MonoBehaviour
{
    public static RegionManager Instance {get; private set;}

    public GameObject[] regions;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    public void GotoRegion(string dest){
        foreach(GameObject rn in regions){
            if(string.Equals(rn.name, dest, StringComparison.OrdinalIgnoreCase)){
                bool wasActive = rn.activeSelf;
                rn.SetActive(true);
                if(GameManager.Instance){
                    GameManager.Instance.SetRegion(dest);
                    GameManager.Instance.ResetPlayerPos();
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
            rn.SetActive(false);
        }
    }

    [Button("Village", EButtonEnableMode.Editor)]
    public void Goto_Village() => GotoRegion("village");
    [Button("FarmLand", EButtonEnableMode.Editor)]
    public void Goto_House() => GotoRegion("house");
    [Button("Cave", EButtonEnableMode.Editor)]
    public void Goto_Cave() => GotoRegion("cave");

    public bool RegionIsActive(string regionName){
        foreach(GameObject rn in regions){
            if(string.Equals(rn.name, regionName, StringComparison.OrdinalIgnoreCase))
                return rn.activeSelf;
        }
        return false;
    }
}