using UnityEngine;
using System;
using System.Collections.Generic;

public class CaveRunStats : MonoBehaviour
{
    public static CaveRunStats Instance { get; private set; }

    public event Action OnChanged;

    public int EnemiesKilled { get; private set; }
    public int MineralsMined { get; private set; }
    public float DamageDealt { get; private set; }
    public float DamageTaken { get; private set; }
    public int RoomsGenerated { get; private set; }
    public int FloorLevel { get; private set; }

    private readonly Dictionary<string, int> lootBuffer = new Dictionary<string, int>();

    public IReadOnlyDictionary<string, int> Loot => lootBuffer;

    public float DamageRatio{
        get{
            float total = DamageDealt + DamageTaken;
            if(total <= 0f) return 0f;
            return DamageDealt / total;
        }
    }

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    public void ResetRun(){
        EnemiesKilled = 0;
        MineralsMined = 0;
        DamageDealt = 0f;
        DamageTaken = 0f;
        RoomsGenerated = 0;
        FloorLevel = 0;
        lootBuffer.Clear();
        OnChanged?.Invoke();
    }

    public void AddEnemyKill(){
        EnemiesKilled++;
        OnChanged?.Invoke();
    }

    public void AddMineral(){
        MineralsMined++;
        OnChanged?.Invoke();
    }

    public void AddDamageDealt(float amount){
        if(amount <= 0f) return;
        DamageDealt += amount;
        OnChanged?.Invoke();
    }

    public void AddDamageTaken(float amount){
        if(amount <= 0f) return;
        DamageTaken += amount;
        OnChanged?.Invoke();
    }

    public void SetRooms(int count){
        RoomsGenerated = count;
        OnChanged?.Invoke();
    }

    public void SetFloorLevel(int level){
        FloorLevel = level;
        OnChanged?.Invoke();
    }

    public void AddLoot(string itemName, int amount){
        if(string.IsNullOrEmpty(itemName) || amount <= 0) return;
        if(lootBuffer.TryGetValue(itemName, out int existing))
            lootBuffer[itemName] = existing + amount;
        else
            lootBuffer[itemName] = amount;
        OnChanged?.Invoke();
    }

    public void FlushLootToInventory(){
        if(InventoryManager.Instance == null) return;
        foreach(var kv in lootBuffer)
            InventoryManager.Instance.AddItem(kv.Key, kv.Value);
        lootBuffer.Clear();
        OnChanged?.Invoke();
    }

    public void DiscardLoot(){
        if(lootBuffer.Count == 0) return;
        lootBuffer.Clear();
        OnChanged?.Invoke();
    }
}