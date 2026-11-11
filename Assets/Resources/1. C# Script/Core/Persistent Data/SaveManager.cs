using UnityEngine;
using NaughtyAttributes;
using System.IO;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [Header("SETTINGS")]
    [SerializeField] private string saveFileName = "save_data.json";
    [SerializeField] private bool useEncryption = true;
    [SerializeField] private string encryptionKey = "CENtwoD";
    [Space(20)]
    [SerializeField] private string savePath;

    private string SavePath => Path.Combine(Application.persistentDataPath, saveFileName);

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    [Button("Show Path")]
    void ShowPath() => savePath = SavePath;

    [Button("Save Game")]
    public void SaveGame(){
        SaveData data = new SaveData();

        data.bicol = GameManager.Instance.bicol;
        data.playerPosition = GameManager.Instance.Player.transform.position;
        data.region = GameManager.Instance.region;
        
        data.orderBoardUpgradeLevel = OrderBoard.Instance.UpgradeLevel;
        data.currentSlots = OrderBoard.Instance.CurrentSlots;
        data.nextSpawnTimer = OrderBoard.Instance.NextSpawnTimer;
        data.activeOrders = OrderBoard.Instance.GetOrdersForSave();
        
        data.inventoryItems = InventoryManager.Instance.GetInventoryForSave();
        data.lastSaveTime = System.DateTime.Now.ToString();

        data.currentDepth = FloorManager.Instance.CurrentDepth;
        data.currentSeed = FloorManager.Instance.CurrentSeed;

        data.brewing = BrewingManager.Instance.GetSaveData();
        data.brewing.isBrewing = BrewingManager.Instance.isBrewing;
        data.brewing.recipeName = BrewingManager.Instance.currentRecipeName;
        data.brewing.remainingBrewingTime = BrewingManager.Instance.remainingBrewingTime;
        data.brewing.baseBrewingDuration = BrewingManager.Instance.baseBrewingDuration;
        data.brewing.successfulHits = BrewingManager.Instance.successfulHits;
        data.brewing.missedHits = BrewingManager.Instance.missedHits;

        string json = JsonUtility.ToJson(data, true);
        if(useEncryption) json = EncryptDecrypt(json);
        File.WriteAllText(SavePath, json);
        
        Debug.Log($"Game saved to: {SavePath}");
    }

    public bool LoadGame(){
        if(!File.Exists(SavePath)){
            Debug.Log("No save file found!");
            return false;
        }

        string json = File.ReadAllText(SavePath);
        if(useEncryption) json = EncryptDecrypt(json);
        SaveData data = JsonUtility.FromJson<SaveData>(json);

        if(data == null){
            Debug.LogError("Failed to parse save file!");
            return false;
        }

        GameObject player = GameManager.Instance.Player;
        //player.transform.position = data.playerPosition;
        GameManager.Instance.SetBicol(data.bicol);
        
        InventoryManager.Instance.LoadFromSave(data.inventoryItems);
        //OrderBoard.Instance.LoadFromSave(data.orderBoardUpgradeLevel, data.currentSlots, data.nextSpawnTimer, data.activeOrders);
        //BrewingManager.Instance.LoadFromSave(data.brewing);

        // if(data.currentDepth > 0 && data.currentSeed != 0){
        //     FloorManager.Instance.SetSeed(data.currentSeed);
        //     FloorManager.Instance.GenerateFloor();
        // }

        Debug.Log($"Game loaded from: {SavePath}");
        return true;
    }

    public void DeleteSave(){
        if(File.Exists(SavePath)){
            File.Delete(SavePath);
            Debug.Log("Save file deleted!");
        }
    }

    public bool HasSaveFile() => File.Exists(SavePath);

    string EncryptDecrypt(string data){
        string result = "";
        for(int i = 0; i < data.Length; i++)
            result += (char)(data[i] ^ encryptionKey[i % encryptionKey.Length]);
        return result;
    }
}