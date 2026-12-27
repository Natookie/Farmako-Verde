using UnityEngine;
using NaughtyAttributes;

public enum QuestDisplayMode { Marker, Progress, Simple }

[CreateAssetMenu(fileName = "Quest Definition", menuName = "Quest/Quest Definition")]
public class QuestDefinition : ScriptableObject
{
    [Header("IDENTITY")]
    public string questId;
    public string title;
    [TextArea(2, 4)] public string description;

    [Header("DISPLAY")]
    public QuestDisplayMode displayMode = QuestDisplayMode.Simple;
    public string completionFormat = "{0}";

    [Header("PROGRESS")]
    [ShowIf(nameof(IsProgressMode))]
    public int targetCount = 1;

    public bool IsMarkerMode => displayMode == QuestDisplayMode.Marker;
    public bool IsProgressMode => displayMode == QuestDisplayMode.Progress;

    void OnValidate(){
        if(displayMode == QuestDisplayMode.Marker && string.IsNullOrEmpty(completionFormat))
            completionFormat = "{0}m";
    }
}