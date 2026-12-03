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
    [SerializeField] private bool showLog = false;

    private string SavePath => Path.Combine(Application.persistentDataPath, saveFileName);

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
        DontDestroyOnLoad(gameObject);
    }

    [Button("Show Path")]
    void ShowPath() => savePath = SavePath;

    [Button("Save Game")]
    public void SaveGame(){
        SaveData data = new SaveData();
        
        //Game Manager
        if(GameManager.Instance != null){
            data.bicol = GameManager.Instance.bicol;
            data.playerPosition = GameManager.Instance.Player.transform.position;
            data.region = GameManager.Instance.region;
        }
        
        //Order Board
        if(OrderBoard.Instance != null){
            data.orderBoardUpgradeLevel = OrderBoard.Instance.UpgradeLevel;
            data.currentSlots = OrderBoard.Instance.CurrentSlots;
            data.nextSpawnTimer = OrderBoard.Instance.NextSpawnTimer;
            data.activeOrders = OrderBoard.Instance.GetOrdersForSave();
        }
        
        //Inventory
        if(InventoryManager.Instance != null){
            data.inventoryItems = InventoryManager.Instance.GetInventoryForSave();
            data.lastSaveTime = System.DateTime.Now.ToString();
        }

        //Floor
        if(FloorManager.Instance != null){
            data.currentDepth = FloorManager.Instance.CurrentDepth;
            data.currentSeed = FloorManager.Instance.CurrentSeed;
        }

        //Brewing
        if(BrewingManager.Instance != null){
            data.brewing = BrewingManager.Instance.GetSaveData();
            data.brewing.isBrewing = BrewingManager.Instance.isBrewing;
            data.brewing.recipeName = BrewingManager.Instance.currentRecipeName;
            data.brewing.remainingBrewingTime = BrewingManager.Instance.remainingBrewingTime;
            data.brewing.baseBrewingDuration = BrewingManager.Instance.baseBrewingDuration;
            data.brewing.successfulHits = BrewingManager.Instance.successfulHits;
            data.brewing.missedHits = BrewingManager.Instance.missedHits;
        }

        string json = JsonUtility.ToJson(data, true);
        if(useEncryption) json = EncryptDecrypt(json);
        File.WriteAllText(SavePath, json);
        
        if(showLog) Debug.Log($"Game saved to: {SavePath}");
    }

    public bool LoadGame(){
        if(!File.Exists(SavePath)){
            if(showLog) Debug.Log("No save file found!");
            return false;
        }

        string json = File.ReadAllText(SavePath);
        if(useEncryption) json = EncryptDecrypt(json);
        SaveData data = JsonUtility.FromJson<SaveData>(json);

        if(data == null){
            if(showLog) Debug.LogError("Failed to parse save file!");
            return false;
        }

        GameObject player = GameManager.Instance.Player;
        //player.transform.position = data.playerPosition;
        if(GameManager.Instance) GameManager.Instance.SetBicol(data.bicol);
        
        if(InventoryManager.Instance) InventoryManager.Instance.LoadFromSave(data.inventoryItems);
        if(OrderBoard.Instance) OrderBoard.Instance.LoadFromSave(data.orderBoardUpgradeLevel, data.currentSlots, data.nextSpawnTimer, data.activeOrders);
        if(BrewingManager.Instance) BrewingManager.Instance.LoadFromSave(data.brewing);

        // if(data.currentDepth > 0 && data.currentSeed != 0){
        //     FloorManager.Instance.SetSeed(data.currentSeed);
        //     FloorManager.Instance.GenerateFloor();
        // }

        if(showLog) Debug.Log($"Game loaded from: {SavePath}");
        return true;
    }

    [Button("Delete Save")]
    public void DeleteSave(){
        if(File.Exists(SavePath)){
            File.Delete(SavePath);
            if(showLog) Debug.Log("Save file deleted!");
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