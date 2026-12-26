using UnityEngine;
using NaughtyAttributes;
using System.Collections.Generic;

public class MarkerTarget : MonoBehaviour
{
    [SerializeField] private string markerId;
    [SerializeField] private Transform anchor;
    [SerializeField] private float heightOffset = 2f;

    public string MarkerId => markerId;
    public Transform Anchor => anchor != null ? anchor : transform;
    public Vector3 WorldPosition => Anchor.position + Vector3.up * heightOffset;

    private static readonly Dictionary<string, MarkerTarget> registry = new Dictionary<string, MarkerTarget>();

    void OnEnable(){
        if(!string.IsNullOrEmpty(markerId)) registry[markerId] = this;
    }

    void OnDisable(){
        if(!string.IsNullOrEmpty(markerId) && registry.TryGetValue(markerId, out MarkerTarget t) && t == this)
            registry.Remove(markerId);
    }

    public static MarkerTarget Find(string id){
        if(string.IsNullOrEmpty(id)) return null;
        return registry.TryGetValue(id, out MarkerTarget t) ? t : null;
    }
}