using UnityEngine;

[CreateAssetMenu(fileName = "Player Identity", menuName = "Game/Player Identity")]
public class PlayerIdentity : ScriptableObject
{
    public string playerName;
    public float currentEXP;
    public float currentLevel;
}