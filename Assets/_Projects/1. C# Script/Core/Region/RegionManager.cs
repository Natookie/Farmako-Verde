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
                rn.SetActive(true);
                if(GameManager.Instance){
                    GameManager.Instance.SetRegion(dest);
                    GameManager.Instance.ResetPlayerPos();
                }

                switch(dest){
                    case "cave": FloorManager.Instance.GenerateFloor(); break;
                    case "village":
                    case "farm":
                        break;
                }

                continue;
            }
            rn.SetActive(false);
        }
    }

    [Button("Village", EButtonEnableMode.Editor)] 
    public void Goto_Village() => GotoRegion("village");
    [Button("FarmLand", EButtonEnableMode.Editor)] 
    public void Goto_Farm() => GotoRegion("farm");
    [Button("Cave", EButtonEnableMode.Editor)] 
    public void Goto_Cave() => GotoRegion("cave");
}