using UnityEngine;

[CreateAssetMenu(fileName = "Remove Marker Effect", menuName = "Quest/Effects/Remove Marker")]
public class RemoveMarkerEffect : QuestEffect
{
    [SerializeField] private string markerIdOverride;

    public override void Execute(string questId){
        if(MarkerManager.Instance == null) return;
        string id = string.IsNullOrEmpty(markerIdOverride) ? questId : markerIdOverride;
        MarkerManager.Instance.RemoveMarker(id);
    }
}