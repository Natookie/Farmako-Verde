using UnityEngine;
using NaughtyAttributes;

[System.Serializable]
public class ShrineRitual
{
    public string itemName;
    public float remainingTime;
    public float totalDuration;
    public bool isReady => remainingTime <= 0f;
}

[System.Serializable]
public class ShrineSaveData
{
    public bool hasRitual;
    public string itemName;
    public float remainingTime;
    public float totalDuration;
}

public class ShrineManager : MonoBehaviour
{
    public static ShrineManager Instance { get; private set; }

    [Header("QUICK DEBUG")]
    [ReadOnly] public ShrineRitual currentRitual;
    [ReadOnly] public bool isRitualActive;
    [ReadOnly] public bool isRitualReady;

    public event System.Action OnShrineChanged;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Update(){
        if(!isRitualActive || currentRitual == null) return;
        if(currentRitual.isReady) return;

        currentRitual.remainingTime -= Time.deltaTime;
        if(currentRitual.remainingTime <= 0f){
            currentRitual.remainingTime = 0f;
            isRitualReady = true;
            OnShrineChanged?.Invoke();
        }
    }

    public bool CanOffer(ItemData item){
        if(item == null) return false;
        if(item.category != ItemCategory.Eggs) return false;
        if(isRitualActive) return false;
        if(!InventoryManager.Instance.HasItem(item.itemName, 1)) return false;
        return true;
    }

    public bool StartRitual(ItemData item){
        if(!CanOffer(item)) return false;

        InventoryManager.Instance.RemoveItem(item.itemName, 1);

        currentRitual = new ShrineRitual{
            itemName = item.itemName,
            remainingTime = item.ritualDuration,
            totalDuration = item.ritualDuration
        };
        isRitualActive = true;
        isRitualReady = false;

        OnShrineChanged?.Invoke();
        return true;
    }

    public ItemData RollWinner(){
        if(!isRitualActive || currentRitual == null) return null;

        ItemData egg = InventoryManager.Instance != null
            ? InventoryManager.Instance.GetItemData(currentRitual.itemName)
            : null;

        if(egg == null || egg.eggDropPool == null) return null;

        return egg.eggDropPool.Roll();
    }

    public bool Collect(ItemData winner){
        if(!isRitualActive || currentRitual == null) return false;
        if(!currentRitual.isReady) return false;

        if(winner != null && InventoryManager.Instance != null)
            InventoryManager.Instance.AddItem(winner.itemName, 1);

        currentRitual = null;
        isRitualActive = false;
        isRitualReady = false;

        OnShrineChanged?.Invoke();
        Debug.Log(winner.itemName);
        return true;
    }

    public float GetProgress01(){
        if(currentRitual == null || currentRitual.totalDuration <= 0f) return 0f;
        return 1f - (currentRitual.remainingTime / currentRitual.totalDuration);
    }

    public ShrineSaveData GetSaveData(){
        ShrineSaveData s = new ShrineSaveData();
        if(isRitualActive && currentRitual != null){
            s.hasRitual = true;
            s.itemName = currentRitual.itemName;
            s.remainingTime = currentRitual.remainingTime;
            s.totalDuration = currentRitual.totalDuration;
        }
        return s;
    }

    public void LoadFromSave(ShrineSaveData save){
        currentRitual = null;
        isRitualActive = false;
        isRitualReady = false;

        if(save != null && save.hasRitual){
            currentRitual = new ShrineRitual{
                itemName = save.itemName,
                remainingTime = save.remainingTime,
                totalDuration = save.totalDuration
            };
            isRitualActive = true;
            isRitualReady = currentRitual.isReady;
        }

        OnShrineChanged?.Invoke();
    }
}