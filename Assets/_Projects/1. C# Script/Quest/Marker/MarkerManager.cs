using UnityEngine;
using System.Collections.Generic;

public class MarkerManager : MonoBehaviour
{
    public static MarkerManager Instance { get; private set; }

    [SerializeField] private MarkerUI markerPrefab;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private bool onlyOneMarkerAtATime = true;

    private readonly Dictionary<string, MarkerUI> activeMarkers = new Dictionary<string, MarkerUI>();
    private readonly Dictionary<string, MarkerTarget> activeTargets = new Dictionary<string, MarkerTarget>();

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Start(){
        if(playerTransform == null){
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if(player != null) playerTransform = player.transform;
        }
    }

    public void AddMarker(string markerId){
        if(string.IsNullOrEmpty(markerId)) return;
        if(activeMarkers.ContainsKey(markerId)) return;
        if(markerPrefab == null){
            Debug.LogWarning("MarkerManager: markerPrefab is not assigned.");
            return;
        }

        MarkerTarget target = MarkerTarget.Find(markerId);
        if(target == null){
            Debug.LogWarning($"MarkerManager: no MarkerTarget with id '{markerId}'.");
            return;
        }

        if(onlyOneMarkerAtATime) ClearAll();

        MarkerUI marker = Instantiate(markerPrefab);
        marker.Init(target, playerTransform);
        activeMarkers[markerId] = marker;
        activeTargets[markerId] = target;
    }

    public void RemoveMarker(string markerId){
        if(string.IsNullOrEmpty(markerId)) return;
        if(activeMarkers.TryGetValue(markerId, out MarkerUI marker)){
            if(marker != null) Destroy(marker.gameObject);
            activeMarkers.Remove(markerId);
            activeTargets.Remove(markerId);
        }
    }

    public void ClearAll(){
        foreach(MarkerUI marker in activeMarkers.Values)
            if(marker != null) Destroy(marker.gameObject);
        activeMarkers.Clear();
        activeTargets.Clear();
    }

    public bool HasMarker(string markerId) =>
        !string.IsNullOrEmpty(markerId) && activeMarkers.ContainsKey(markerId);

    public MarkerTarget GetPrimaryTarget(){
        foreach(MarkerTarget t in activeTargets.Values)
            if(t != null) return t;
        return null;
    }
}