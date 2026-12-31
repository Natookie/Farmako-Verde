using UnityEngine;

public static class QuestEvents
{
    public static event System.Action<QuestEvent> OnQuestEvent;

    public static void Raise(QuestEventType type, string key, int amount = 1){
        OnQuestEvent?.Invoke(new QuestEvent{ type = type, key = key, amount = amount });
    }

    public static void Planted(CropData crop){
        if(crop == null || crop.seedItem == null) return;
        OnQuestEvent?.Invoke(new QuestEvent{
            type = QuestEventType.Planted,
            key = crop.seedItem.itemName,
            amount = 1,
            item = crop.seedItem
        });
    }

    public static void Harvested(ItemData harvestItem, int amount){
        if(harvestItem == null) return;
        OnQuestEvent?.Invoke(new QuestEvent{
            type = QuestEventType.Harvested,
            key = harvestItem.itemName,
            amount = amount,
            item = harvestItem
        });
    }

    public static void TalkedTo(Speaker speaker){
        if(speaker == null) return;
        OnQuestEvent?.Invoke(new QuestEvent{
            type = QuestEventType.TalkedTo,
            key = speaker.speakerName,
            amount = 1,
            speaker = speaker
        });
    }

    public static void TalkedTo(string npcName){
        if(string.IsNullOrEmpty(npcName)) return;
        OnQuestEvent?.Invoke(new QuestEvent{
            type = QuestEventType.TalkedTo,
            key = npcName,
            amount = 1,
            speaker = null
        });
    }

    public static void Equipped(ItemData item){
        if(item == null) return;
        OnQuestEvent?.Invoke(new QuestEvent{
            type = QuestEventType.Equipped,
            key = item.itemName,
            amount = 1,
            item = item
        });
    }

    public static void EnteredArea(string areaId){
        if(string.IsNullOrEmpty(areaId)) return;
        OnQuestEvent?.Invoke(new QuestEvent{
            type = QuestEventType.EnteredArea,
            key = areaId,
            amount = 1
        });
    }

    public static void Interacted(string targetId){
        if(string.IsNullOrEmpty(targetId)) return;
        OnQuestEvent?.Invoke(new QuestEvent{
            type = QuestEventType.Interacted,
            key = targetId,
            amount = 1
        });
    }

    public static void Killed(string monsterName){
        Raise(QuestEventType.Killed, monsterName, 1);
    }

    public static void ItemObtained(string itemName, int amount){
        Raise(QuestEventType.ItemObtained, itemName, amount);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnQuestEvent = null;
}