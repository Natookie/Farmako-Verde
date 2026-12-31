using Nova;
using UnityEngine;

public class HUDUI : MonoBehaviour
{
    [Header("INFO")]
    [SerializeField] private TextBlock dayText;
    [SerializeField] private TextBlock bicolText;
    [SerializeField] private TextBlock timeText;

    [Header("QUEST")]
    [SerializeField] private GameObject questContent;
    [SerializeField] private PanelAnimator questAnimator;
    [SerializeField] private TextBlock questTitle;
    [SerializeField] private TextBlock questDescription;
    [SerializeField] private TextBlock questCompletion;
    [SerializeField] private Transform playerTransform;

    public void UpdateDay(int value){
        if(dayText == null) return;
        dayText.Text = "Day " + value.ToString();
    }

    public void UpdateCurrency(int value){
        if(bicolText == null) return;
        bicolText.Text = value.ToString();
    }

    public void UpdateTime(string display){
        if(timeText == null) return;
        timeText.Text = display;
    }

    public void UpdateTime(int minuteOfDay){
        if(timeText == null) return;
        timeText.Text = TimeOfDay.FormatAmPm(minuteOfDay);
    }

    public void ToggleQuestContent(){
        if(questContent == null) return;

        if(questContent.activeSelf){
            if(questAnimator != null) questAnimator.CloseAndDisable();
            else questContent.SetActive(false);
        }
        else questContent.SetActive(true);
    }

    void Update(){
        RefreshQuest();
    }

    void RefreshQuest(){
        if(QuestManager.Instance == null) return;

        QuestInstance inst = QuestManager.Instance.GetPrimaryQuest();
        if(inst == null || inst.definition == null){
            if(questTitle != null) questTitle.Text = "No Active Quest";
            if(questDescription != null) questDescription.Text = "";
            if(questCompletion != null) questCompletion.Text = "";
            return;
        }

        QuestDefinition def = inst.definition;

        if(questTitle != null) questTitle.Text = def.title;
        if(questDescription != null) questDescription.Text = def.description;

        if(questCompletion == null) return;

        if(def.objectives == null || def.objectives.Count == 0){
            questCompletion.Text = "";
            return;
        }

        if(def.objectives.Count == 1){
            QuestObjective obj = def.objectives[0];
            if(obj == null){
                questCompletion.Text = "";
                return;
            }

            int progress = inst.objectiveProgress != null && inst.objectiveProgress.Length > 0
                ? inst.objectiveProgress[0]
                : 0;

            questCompletion.Text = obj.GetProgressDisplay(progress);
            return;
        }

        int sumProgress = 0;
        int sumTarget = 0;

        for(int i = 0; i < def.objectives.Count; i++){
            QuestObjective obj = def.objectives[i];
            if(obj == null) continue;

            int progress = inst.objectiveProgress != null && i < inst.objectiveProgress.Length
                ? inst.objectiveProgress[i]
                : 0;

            int target = Mathf.Max(1, obj.TargetCount);
            sumProgress += Mathf.Clamp(progress, 0, target);
            sumTarget += target;
        }

        if(sumTarget <= 0){
            questCompletion.Text = "";
            return;
        }

        questCompletion.Text = $"{sumProgress}/{sumTarget}";
    }
}