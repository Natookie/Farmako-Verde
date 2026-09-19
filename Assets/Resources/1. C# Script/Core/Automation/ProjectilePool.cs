using UnityEngine;
using System.Collections.Generic;

public class ProjectilePool : MonoBehaviour
{
    public static ProjectilePool Instance { get; private set; }

    private Dictionary<PlayerProjectile, Stack<PlayerProjectile>> pool = 
        new Dictionary<PlayerProjectile, Stack<PlayerProjectile>>();

    private Dictionary<PlayerProjectile, PlayerProjectile> instanceToPrefab = 
        new Dictionary<PlayerProjectile, PlayerProjectile>();

    void Awake(){
        if(Instance == null) Instance = this;
        else{ Destroy(gameObject); return; }
    }

    public PlayerProjectile Get(PlayerProjectile prefab, Vector3 position){
        if(prefab == null) return null;

        if(!pool.ContainsKey(prefab)) pool[prefab] = new Stack<PlayerProjectile>();
        PlayerProjectile proj;

        if(pool[prefab].Count > 0) proj = pool[prefab].Pop();
        else{
            proj = Instantiate(prefab, position, Quaternion.identity, transform);
            instanceToPrefab[proj] = prefab;
        }

        proj.transform.position = position;
        proj.gameObject.SetActive(true);
        return proj;
    }

    public void Release(PlayerProjectile proj){
        if(proj == null) return;

        proj.gameObject.SetActive(false);
        if(!instanceToPrefab.TryGetValue(proj, out PlayerProjectile prefab)) return;
        pool[prefab].Push(proj);
    }
}