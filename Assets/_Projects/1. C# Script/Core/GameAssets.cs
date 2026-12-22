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

    [Header("PLAYER")]
    public PlayerStats playerStats;
    public PlayerIdentity playerIdentity;

    [Header("SHADER / MATERIAL")]
    public Material fadeMat;

    [Header("CAVE ASSETS")]
    public GameObject genericWallPrefab;
    public GameObject genericFloorPrefab;
    public GameObject mineralNodePrefab;
    [Space(10)]
    public GameObject pickupPrefab;
    public GameObject enemyPrefab;
    public GameObject stairsPrefab;

    [Header("UI ASSETS")]
    public GameObject damageNumberPrefab;
    public GameObject itemSlotPrefab;
    public GameObject itemRowPrefab;
    public GameObject shopRowPrefab;
}