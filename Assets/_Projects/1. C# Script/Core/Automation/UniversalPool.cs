using UnityEngine;
using System.Collections.Generic;

public class UniversalPool : MonoBehaviour
{
    public static UniversalPool Instance { get; private set; }

    [System.Serializable]
    public class PoolEntry
    {
        public GameObject prefab;
        public Transform parent;
        public int prewarm = 8;
    }

    [SerializeField] private List<PoolEntry> entries = new List<PoolEntry>();

    private readonly Dictionary<GameObject, Stack<GameObject>> pools =
        new Dictionary<GameObject, Stack<GameObject>>();

    private readonly Dictionary<GameObject, GameObject> instanceToPrefab =
        new Dictionary<GameObject, GameObject>();

    private readonly Dictionary<GameObject, Transform> prefabToParent =
        new Dictionary<GameObject, Transform>();

    void Awake(){
        if(Instance == null) Instance = this;
        else{ Destroy(gameObject); return; }

        PrewarmAll();
    }

    void OnDestroy(){
        if(Instance == this) Instance = null;
    }

    void PrewarmAll(){
        foreach(PoolEntry entry in entries){
            if(entry == null || entry.prefab == null) continue;

            if(!pools.TryGetValue(entry.prefab, out Stack<GameObject> stack)){
                stack = new Stack<GameObject>();
                pools[entry.prefab] = stack;
            }

            prefabToParent[entry.prefab] = entry.parent != null ? entry.parent : transform;

            for(int i = 0; i < entry.prewarm; i++){
                GameObject obj = CreateInstance(entry.prefab);
                obj.SetActive(false);
                stack.Push(obj);
            }
        }
    }

    GameObject CreateInstance(GameObject prefab){
        Transform parent = prefabToParent.TryGetValue(prefab, out Transform p) ? p : transform;
        GameObject obj = Instantiate(prefab, parent);
        instanceToPrefab[obj] = prefab;
        return obj;
    }

    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation){
        if(prefab == null) return null;

        if(!pools.TryGetValue(prefab, out Stack<GameObject> stack)){
            stack = new Stack<GameObject>();
            pools[prefab] = stack;
            if(!prefabToParent.ContainsKey(prefab))
                prefabToParent[prefab] = transform;
        }

        GameObject obj = null;
        while(stack.Count > 0 && obj == null) obj = stack.Pop();

        if(obj == null) obj = CreateInstance(prefab);

        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);
        return obj;
    }

    public T Get<T>(GameObject prefab, Vector3 position, Quaternion rotation) where T : Component{
        GameObject obj = Get(prefab, position, rotation);
        if(obj == null) return null;
        return obj.GetComponent<T>();
    }

    public T Get<T>(GameObject prefab, Vector3 position) where T : Component{
        return Get<T>(prefab, position, Quaternion.identity);
    }

    public void Release(GameObject obj){
        if(obj == null) return;

        obj.SetActive(false);

        if(!instanceToPrefab.TryGetValue(obj, out GameObject prefab)){
            Debug.LogWarning($"UniversalPool.Release: no prefab registered for instance '{obj.name}'. Destroying instead.");
            Destroy(obj);
            return;
        }

        if(!pools.TryGetValue(prefab, out Stack<GameObject> stack)){
            stack = new Stack<GameObject>();
            pools[prefab] = stack;
        }

        stack.Push(obj);
    }

    public void Release<T>(T component) where T : Component{
        if(component == null) return;
        Release(component.gameObject);
    }
}