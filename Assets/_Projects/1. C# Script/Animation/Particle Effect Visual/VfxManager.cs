using UnityEngine;
using System.Collections.Generic;

public class VfxManager : MonoBehaviour
{
    public static VfxManager Instance { get; private set; }

    [Header("FARM")]
    [SerializeField] private ParticleSystem tillDustPrefab;
    [SerializeField] private ParticleSystem waterSplashPrefab;
    [SerializeField] private ParticleSystem plantPuffPrefab;
    [SerializeField] private ParticleSystem harvestBurstPrefab;

    [Header("PLAYER")]
    [SerializeField] private ParticleSystem dirtPuffPrefab;
    [SerializeField] private ParticleSystem floorTransitionPrefab;

    [Header("MINING")]
    [SerializeField] private MiningVfxController miningVfxPrefab;

    [Header("SETTINGS")]
    [SerializeField] private float defaultLifetime = 2f;

    private readonly Dictionary<ParticleSystem, float> lifetimes = new Dictionary<ParticleSystem, float>();
    private readonly List<PendingRelease> pending = new List<PendingRelease>();

    private struct PendingRelease
    {
        public GameObject obj;
        public float releaseAt;
    }

    void Awake(){
        if(Instance == null) Instance = this;
        else{ Destroy(gameObject); return; }

        RegisterLifetime(tillDustPrefab);
        RegisterLifetime(waterSplashPrefab);
        RegisterLifetime(plantPuffPrefab);
        RegisterLifetime(harvestBurstPrefab);
        RegisterLifetime(dirtPuffPrefab);
        RegisterLifetime(floorTransitionPrefab);
    }

    void OnDestroy(){
        if(Instance == this) Instance = null;
    }

    void RegisterLifetime(ParticleSystem prefab){
        if(prefab == null) return;
        ParticleSystem.MainModule main = prefab.main;
        float duration = main.duration;
        float startLifetime = main.startLifetime.constantMax;
        lifetimes[prefab] = Mathf.Max(duration, startLifetime) + 0.2f;
    }

    void Update(){
        float now = Time.time;
        for(int i = pending.Count - 1; i >= 0; i--){
            if(now >= pending[i].releaseAt){
                GameObject obj = pending[i].obj;
                pending.RemoveAt(i);
                if(obj != null && UniversalPool.Instance != null)
                    UniversalPool.Instance.Release(obj);
            }
        }
    }

    public void PlayTillDust(Vector3 pos)        => PlaySimple(tillDustPrefab, pos);
    public void PlayWaterSplash(Vector3 pos)     => PlaySimple(waterSplashPrefab, pos);
    public void PlayPlantPuff(Vector3 pos)       => PlaySimple(plantPuffPrefab, pos);
    public void PlayHarvestBurst(Vector3 pos)    => PlaySimple(harvestBurstPrefab, pos);
    public void PlayDirtPuff(Vector3 pos)        => PlaySimple(dirtPuffPrefab, pos);
    public void PlayFloorTransition(Vector3 pos) => PlaySimple(floorTransitionPrefab, pos);

    public void PlayMining(Vector3 pos, Vector3 dir, bool didHit){
        if(miningVfxPrefab == null) return;
        if(UniversalPool.Instance == null) return;

        Quaternion rot = dir.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(dir, Vector3.up)
            : Quaternion.identity;

        MiningVfxController vfx = UniversalPool.Instance.Get<MiningVfxController>(miningVfxPrefab.gameObject, pos, rot);
        if(vfx == null) return;

        vfx.Play(dir, didHit);
    }

    void PlaySimple(ParticleSystem prefab, Vector3 pos){
        if(prefab == null) return;
        if(UniversalPool.Instance == null) return;

        ParticleSystem ps = UniversalPool.Instance.Get<ParticleSystem>(prefab.gameObject, pos, Quaternion.identity);
        if(ps == null) return;

        ps.Play();

        float life = lifetimes.TryGetValue(prefab, out float l) ? l : defaultLifetime;
        pending.Add(new PendingRelease{ obj = ps.gameObject, releaseAt = Time.time + life });
    }
}