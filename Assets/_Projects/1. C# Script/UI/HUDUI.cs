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
    [SerializeField] private PanelAnimator questContentAnimator;
    [Space(10)]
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
            if(questContentAnimator != null) questContentAnimator.CloseAndDisable();
            else questContent.SetActive(false);
        }
        else{
            questContent.SetActive(true);
        }
    }

    void Update(){
        RefreshQuest();
    }

    void RefreshQuest(){
        if(QuestManager.Instance == null) return;

        string id = QuestManager.Instance.GetPrimaryQuestId();
        if(string.IsNullOrEmpty(id)){
            if(questTitle != null) questTitle.Text = "No Active Quest";
            if(questDescription != null) questDescription.Text = "";
            if(questCompletion != null) questCompletion.Text = "";
            return;
        }

        QuestDefinition def = QuestManager.Instance.GetDefinition(id);
        if(def == null){
            if(questTitle != null) questTitle.Text = "";
            if(questDescription != null) questDescription.Text = id;
            if(questCompletion != null) questCompletion.Text = "";
            return;
        }

        if(questTitle != null) questTitle.Text = def.title;
        if(questDescription != null) questDescription.Text = def.description;

        if(questCompletion == null) return;

        switch(def.displayMode){
            case QuestDisplayMode.Marker:
                questCompletion.Text = FormatMarker(def);
                break;
            case QuestDisplayMode.Progress:
                questCompletion.Text = FormatProgress(def, id);
                break;
            default:
                questCompletion.Text = string.IsNullOrEmpty(def.completionFormat) ? "" : def.completionFormat;
                break;
        }
    }

    string FormatMarker(QuestDefinition def){
        if(playerTransform == null || MarkerManager.Instance == null) return "";
        MarkerTarget target = MarkerManager.Instance.GetPrimaryTarget();
        if(target == null) return "";

        float dist = Vector3.Distance(playerTransform.position, target.WorldPosition);
        return string.Format(def.completionFormat, Mathf.RoundToInt(dist));
    }

    string FormatProgress(QuestDefinition def, string id){
        int current = QuestManager.Instance.GetProgress(id);
        return string.Format(def.completionFormat, current, def.targetCount);
    }
}