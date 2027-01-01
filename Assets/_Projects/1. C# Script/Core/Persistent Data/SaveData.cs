using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    [Header("PLAYER")]
    public int bicol;
    public Vector3 playerPosition;
    public string region;

    [Header("EXP")]
    public PlayerExpSave playerExp = new PlayerExpSave();

    [Header("ORDER BOARD")]
    public int orderBoardUpgradeLevel;
    public List<OrderSlotSave> orderSlots = new List<OrderSlotSave>();

    [Header("INVENTORY")]
    public List<InventorySaveData> inventoryItems = new List<InventorySaveData>();

    [Header("HOTBAR")]
    public List<string> toolHotbar = new List<string>();
    public List<string> flexHotbar = new List<string>();
    public string activePet = "";
    public int activeToolIndex = 0;
    public int activeFlexIndex = 0;

    [Header("BREWING")]
    public BrewingSaveData brewing = new BrewingSaveData();

    [Header("FLOOR")]
    public int currentDepth;
    public int currentSeed;

    [Header("EQUIPMENT")]
    public List<string> equippedItems = new List<string>();

    [Header("DIALOGUE")]
    public List<string> dialogueFlags = new List<string>();

    [Header("FARM")]
    public List<FarmTileSave> farmTiles = new List<FarmTileSave>();

    [Header("CALENDAR")]
    public CalendarData calendar = new CalendarData();

    [Header("QUESTS")]
    public List<string> activeQuests = new List<string>();
    public List<string> completedQuests = new List<string>();
    public List<QuestProgressSave> questProgress = new List<QuestProgressSave>();

    [Header("TIMESTAMP")]
    public string lastSaveTime;
}

[System.Serializable]
public class PlayerExpSave
{
    public int level;
    public float currentExp;
}

[System.Serializable]
public class OrderSlotSave
{
    public int slotIndex;
    public bool isFilled;
    public long nextSpawnUnix;

    public string orderName;
    public int orderPrice;
    public string customerName;
    public string orderDescription;
}

[System.Serializable]
public class InventorySaveData
{
    public string itemName;
    public int quantity;
}

[System.Serializable]
public class BrewingSaveData
{
    public bool isBrewing;
    public string recipeName;
    public float remainingBrewingTime;
    public float baseBrewingDuration;
    public int successfulHits;
    public int missedHits;
    public long brewingStartUnix;
    public long brewingEndUnix;
}

[System.Serializable]
public class FarmTileSave
{
    public string tileId;
    public int state;
    public string cropName;
    public int currentStage;
    public bool isWatered;
    public long stageStartUnix;
}

[System.Serializable]
public class CalendarData
{
    public int currentYear = 1;
    public int currentMonth = 1;
    public int currentDayOfMonth = 1;
    public int totalDays = 0;
    public int currentMinuteOfDay = 0;
    public string currentTimeDisplay = "";
}

[System.Serializable]
public class QuestProgressSave
{
    public string questId;
    public int[] objectiveProgress;
}