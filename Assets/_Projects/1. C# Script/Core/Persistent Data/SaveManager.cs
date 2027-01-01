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
        data.lastSaveTime = System.DateTime.Now.ToString();

        if(GameManager.Instance != null){
            data.bicol = GameManager.Instance.bicol;
            data.playerPosition = GameManager.Instance.Player.transform.position;
            data.region = GameManager.Instance.region;

            if(GameManager.Instance.Player != null){
                PlayerExp exp = GameManager.Instance.Player.GetComponent<PlayerExp>();
                if(exp != null) data.playerExp = exp.ToSave();
            }
        }

        if(OrderBoardManager.Instance != null){
            data.orderBoardUpgradeLevel = OrderBoardManager.Instance.UpgradeLevel;
            data.orderSlots = OrderBoardManager.Instance.GetSlotsForSave();
        }

        if(InventoryManager.Instance != null){
            data.inventoryItems = InventoryManager.Instance.GetInventoryForSave();
        }

        if(InventoryUI.Instance != null){
            InventoryUI.Instance.GetHotbarForSave(
                out data.toolHotbar,
                out data.flexHotbar,
                out data.activePet,
                out data.activeToolIndex,
                out data.activeFlexIndex
            );
        }

        if(FloorManager.Instance != null){
            data.currentDepth = FloorManager.Instance.CurrentDepth;
            data.currentSeed = FloorManager.Instance.CurrentSeed;
        }

        if(BrewingManager.Instance != null){
            data.brewing = BrewingManager.Instance.GetSaveData();
            data.brewing.isBrewing = BrewingManager.Instance.isBrewing;
            data.brewing.recipeName = BrewingManager.Instance.currentRecipeName;
            data.brewing.remainingBrewingTime = BrewingManager.Instance.remainingBrewingTime;
            data.brewing.baseBrewingDuration = BrewingManager.Instance.baseBrewingDuration;
            data.brewing.successfulHits = BrewingManager.Instance.successfulHits;
            data.brewing.missedHits = BrewingManager.Instance.missedHits;
        }

        data.dialogueFlags = DialogueFlags.Snapshot();

        if(FarmManager.Instance != null){
            data.farmTiles = FarmManager.Instance.GetSaveData();
        }

        if(QuestManager.Instance != null){
            data.activeQuests = QuestManager.Instance.SnapshotActive();
            data.completedQuests = QuestManager.Instance.SnapshotCompleted();
            data.questProgress = QuestManager.Instance.SnapshotActiveProgress();
        }

        if(CalendarSystem.Instance != null) CalendarSystem.Instance.Snapshot(data.calendar);
        if(DaySystem.Instance != null) DaySystem.Instance.SnapshotTime(data.calendar);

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

        if(GameManager.Instance) GameManager.Instance.SetBicol(data.bicol);

        if(GameManager.Instance != null && GameManager.Instance.Player != null){
            PlayerExp exp = GameManager.Instance.Player.GetComponent<PlayerExp>();
            if(exp != null) exp.FromSave(data.playerExp);
        }

        if(InventoryManager.Instance) InventoryManager.Instance.LoadFromSave(data.inventoryItems);

        if(InventoryUI.Instance && InventoryManager.Instance != null){
            InventoryUI.Instance.LoadHotbarFromSave(
                data.toolHotbar,
                data.flexHotbar,
                data.activePet,
                data.activeToolIndex,
                data.activeFlexIndex
            );
        }

        if(OrderBoardManager.Instance)
            OrderBoardManager.Instance.LoadFromSave(data.orderBoardUpgradeLevel, data.orderSlots);

        if(BrewingManager.Instance) BrewingManager.Instance.LoadFromSave(data.brewing);

        if(data.currentDepth > 0 && data.currentSeed != 0 && FloorManager.Instance){
            FloorManager.Instance.SetSeed(data.currentSeed);
            FloorManager.Instance.GenerateFloor();
        }

        if(FarmManager.Instance) FarmManager.Instance.LoadSaveData(data.farmTiles);
        DialogueFlags.Restore(data.dialogueFlags);

       if(QuestManager.Instance != null) QuestManager.Instance.Restore(data.activeQuests, data.completedQuests, data.questProgress);

        if(CalendarSystem.Instance != null) CalendarSystem.Instance.Restore(data.calendar);
        if(DaySystem.Instance != null){
            DaySystem.Instance.RestoreDay(data.calendar.totalDays);
            DaySystem.Instance.RestoreTime(data.calendar);
        }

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

    [Button("Nuke Save Data")]
    public void NukeSaveData(){
        SaveData data = new SaveData();
        data.lastSaveTime = System.DateTime.Now.ToString();

        string json = JsonUtility.ToJson(data, true);
        if(useEncryption) json = EncryptDecrypt(json);
        File.WriteAllText(SavePath, json);

        if(showLog) Debug.Log($"Save data nuked (file kept): {SavePath}");
    }

    [Button("Reset First Interactions")]
    void ResetFirstInteractions(){
        DialogueFlags.ClearAll();

        if(!File.Exists(SavePath)){
            if(showLog) Debug.Log("Dialogue flags cleared in memory (no save file to update).");
            return;
        }

        string json = File.ReadAllText(SavePath);
        if(useEncryption) json = EncryptDecrypt(json);
        SaveData data = JsonUtility.FromJson<SaveData>(json);

        if(data == null){
            if(showLog) Debug.LogError("Failed to parse save file while resetting flags.");
            return;
        }

        data.dialogueFlags.Clear();

        string outJson = JsonUtility.ToJson(data, true);
        if(useEncryption) outJson = EncryptDecrypt(outJson);
        File.WriteAllText(SavePath, outJson);

        if(showLog) Debug.Log("Dialogue flags reset (memory + save).");
    }

    public bool HasSaveFile() => File.Exists(SavePath);

    string EncryptDecrypt(string data){
        if(string.IsNullOrEmpty(data)) return data;

        char[] chars = new char[data.Length];
        for(int i = 0; i < data.Length; i++)
            chars[i] = (char)(data[i] ^ encryptionKey[i % encryptionKey.Length]);

        return new string(chars);
    }
}