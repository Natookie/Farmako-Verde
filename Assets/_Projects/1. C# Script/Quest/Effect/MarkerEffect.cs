using UnityEngine;

[CreateAssetMenu(fileName = "Toggle Marker Effect", menuName = "Quest/Effects/Marker")]
public class MarkerEffect : QuestEffect
{
    [SerializeField] private string markerIdOverride;

    public override void Execute(string questId, bool isComplete){
        if(MarkerManager.Instance == null) return;

        string id = string.IsNullOrEmpty(markerIdOverride) ? questId : markerIdOverride;

        if(isComplete) MarkerManager.Instance.RemoveMarker(id);
        else MarkerManager.Instance.AddMarker(id);
    }
}