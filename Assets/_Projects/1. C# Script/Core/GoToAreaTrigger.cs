using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(Collider))]
public class GoToAreaTrigger : MonoBehaviour
{
    [SerializeField] private string id;
    [SerializeField] private string requiredTag = "Player";

    private static readonly Dictionary<string, GoToAreaTrigger> registry = new Dictionary<string, GoToAreaTrigger>();

    private bool playerInside;

    public string Id => id;
    public bool PlayerInside => playerInside;

    public static GoToAreaTrigger Find(string areaId){
        if(string.IsNullOrEmpty(areaId)) return null;
        return registry.TryGetValue(areaId, out GoToAreaTrigger t) ? t : null;
    }

    void Reset(){
        Collider c = GetComponent<Collider>();
        if(c != null) c.isTrigger = true;
    }

    void OnEnable(){
        if(!string.IsNullOrEmpty(id)) registry[id] = this;
    }

    void OnDisable(){
        if(!string.IsNullOrEmpty(id) && registry.TryGetValue(id, out GoToAreaTrigger t) && t == this)
            registry.Remove(id);
    }

    void OnTriggerEnter(Collider other){
        if(!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag)) return;
        playerInside = true;
        QuestEvents.EnteredArea(id);
    }

    void OnTriggerExit(Collider other){
        if(!string.IsNullOrEmpty(requiredTag) && !other.CompareTag(requiredTag)) return;
        playerInside = false;
    }
}