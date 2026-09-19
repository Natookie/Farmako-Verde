using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Speaker", menuName = "Dialogue/Speaker")]
public class Speaker : ScriptableObject
{
    [Header("IDENTITY")]
    public string speakerName;

    [Header("PORTRAITS"), Tooltip("0 = Default")]
    public Sprite[] portraits;

    public Sprite GetPortrait(int index){
        if(portraits == null || portraits.Length == 0) return null;
        if(index < 0 || index >= portraits.Length) return portraits[0];
        return portraits[index];
    }
}