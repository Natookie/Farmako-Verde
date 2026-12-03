using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class SaveData
{
    [Header("PLAYER")]
    public int bicol;
    public Vector3 playerPosition;
    public string region;
    
    [Header("ORDER BOARD")]
    public int orderBoardUpgradeLevel;
    public int currentSlots;
    public float nextSpawnTimer;
    public List<OrderSaveData> activeOrders = new List<OrderSaveData>();
    
    [Header("INVENTORY")]
    public List<InventorySaveData> inventoryItems = new List<InventorySaveData>();

    [Header("BREWING")]
    public BrewingSaveData brewing = new BrewingSaveData();

    [Header("FLOOR")]
    public int currentDepth;
    public int currentSeed;

    [Header("EQUIPMENT")]
    public List<string> equippedItems = new List<string>();

    [Header("TIMESTAMP")]
    public string lastSaveTime;
}

[System.Serializable]
public class OrderSaveData
{
    public string orderName;
    public int orderPrice;
    public string customerName;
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
}