using UnityEngine;

[CreateAssetMenu(fileName = "Game Assets", menuName = "Game/Assets")]
public class GameAssets : ScriptableObject
{
    private static GameAssets _instance;
    public static GameAssets Instance {
        get{
            if(_instance == null) _instance = Resources.Load<GameAssets>("GameAssets");
            return _instance;
        }
    }

    public GameObject pickupPrefab;
    public GameObject mineralNodePrefab;
    public GameObject enemyPrefab;
    public GameObject stairsPrefab;

    public GameObject damageNumberPrefab;
    public GameObject itemSlotPrefab;
}