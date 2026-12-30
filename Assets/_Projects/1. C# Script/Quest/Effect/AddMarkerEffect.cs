using UnityEngine;

[CreateAssetMenu(fileName = "Add Marker Effect", menuName = "Quest/Effects/Add Marker")]
public class AddMarkerEffect : QuestEffect
{
    [SerializeField] private string markerIdOverride;

    public override void Execute(string questId){
        if(MarkerManager.Instance == null) return;
        string id = string.IsNullOrEmpty(markerIdOverride) ? questId : markerIdOverride;
        MarkerManager.Instance.AddMarker(id);
    }
}