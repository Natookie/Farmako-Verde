using UnityEngine;
using NaughtyAttributes;

public class QuestTrigger : MonoBehaviour
{
    public enum TriggerMode { OnEnable, OnTriggerEnter, Manual }

    [Header("QUEST")]
    [SerializeField] private QuestDefinition quest;

    [Header("TRIGGER")]
    [SerializeField] private TriggerMode mode = TriggerMode.Manual;
    [SerializeField] private string requiredTag = "Player";
    [SerializeField] private bool onlyOnce = true;

    private bool fired;

    void OnEnable(){
        if(mode == TriggerMode.OnEnable) Trigger();
    }

    void OnTriggerEnter(Collider other){
        if(mode != TriggerMode.OnTriggerEnter) return;
        if(!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag)) return;
        Trigger();
    }

    [Button("TRIGGER", EButtonEnableMode.Playmode)]
    public void Trigger(){
        if(quest == null) return;
        if(onlyOnce && fired) return;
        if(QuestManager.Instance == null) return;

        QuestManager.Instance.StartQuest(quest.questId);
        fired = true;
    }
}