using UnityEngine;

[CreateAssetMenu(fileName = "Grant Items Effect", menuName = "Quest/Effects/Grant Items")]
public class GrantItemsEffect : QuestEffect
{
    [System.Serializable]
    public class Entry
    {
        public ItemData item;
        [Min(1)] public int quantity = 1;
    }

    [SerializeField] private Entry[] entries;

    public override void Execute(string questId, bool isComplete){
        if(entries == null) return;
        if(InventoryManager.Instance == null) return;

        for(int i = 0; i < entries.Length; i++){
            Entry e = entries[i];
            if(e == null || e.item == null || e.quantity <= 0) continue;
            InventoryManager.Instance.AddItem(e.item.itemName, e.quantity);
        }
    }
}