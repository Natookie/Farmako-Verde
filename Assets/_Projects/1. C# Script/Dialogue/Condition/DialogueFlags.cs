using UnityEngine;
using System.Collections.Generic;

public static class DialogueFlags
{
    public static string CurrentTriggerKey { get; set; }

    private static readonly HashSet<string> flags = new HashSet<string>();

    public static bool Has(string key) => !string.IsNullOrEmpty(key) && flags.Contains(key);

    public static void Set(string key){
        if(string.IsNullOrEmpty(key)) return;
        flags.Add(key);
    }

    public static void Clear(string key){
        if(string.IsNullOrEmpty(key)) return;
        flags.Remove(key);
    }

    public static void ClearAll() => flags.Clear();

    public static List<string> Snapshot() => new List<string>(flags);

    public static void Restore(IEnumerable<string> keys){
        flags.Clear();
        if(keys == null) return;
        foreach(string k in keys){
            if(!string.IsNullOrEmpty(k)) flags.Add(k);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics(){
        CurrentTriggerKey = null;
        flags.Clear();
    }
}