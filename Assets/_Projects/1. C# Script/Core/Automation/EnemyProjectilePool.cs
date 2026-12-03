using UnityEngine;
using System.Collections.Generic;

public class EnemyProjectilePool : MonoBehaviour
{
    public static EnemyProjectilePool Instance {get; private set;}

    private readonly Dictionary<GameObject, Stack<EnemyProjectile>> pools =
        new Dictionary<GameObject, Stack<EnemyProjectile>>();

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    public EnemyProjectile Get(GameObject prefab, Vector3 position){
        if(prefab == null) return null;

        if(!pools.TryGetValue(prefab, out Stack<EnemyProjectile> stack)){
            stack = new Stack<EnemyProjectile>();
            pools[prefab] = stack;
        }

        EnemyProjectile proj = null;
        while(stack.Count > 0 && proj == null) proj = stack.Pop();

        if(proj == null){
            GameObject obj = Instantiate(prefab);
            proj = obj.GetComponent<EnemyProjectile>();
            if(proj == null){
                Debug.LogError("Enemy projectile prefab is missing EnemyProjectile component!");
                Destroy(obj);
                return null;
            }
        }

        proj.transform.position = position;
        proj.transform.rotation = Quaternion.identity;
        proj.gameObject.SetActive(true);
        return proj;
    }

    public void Release(EnemyProjectile proj){
        if(proj == null) return;

        proj.gameObject.SetActive(false);

        GameObject prefab = null;
        foreach(var kvp in pools){
            if(kvp.Value.Count > 0){ prefab = kvp.Key; break; }
        }

        Stack<EnemyProjectile> stack;
        if(prefab != null && pools.TryGetValue(prefab, out stack))
            stack.Push(proj);
        else{
            if(!projPrefabMap.TryGetValue(proj.GetInstanceID(), out GameObject key)){
                proj.gameObject.SetActive(false);
                return;
            }
            pools[key].Push(proj);
        }
    }

    private readonly Dictionary<int, GameObject> projPrefabMap =
        new Dictionary<int, GameObject>();
}