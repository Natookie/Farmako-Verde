using UnityEngine;

public class MiningVfxController : MonoBehaviour
{
    [SerializeField] private ParticleSystem slash;
    [SerializeField] private ParticleSystem sparks;
    [SerializeField] private ParticleSystem stoneHit;
    [SerializeField] private float lifetime = 1.0f;

    private float timer;
    private bool active;

    public void Play(Vector3 direction, bool didHit){
        if(direction.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

        if(slash != null) slash.Play();

        if(didHit){
            if(sparks != null) sparks.Play();
            if(stoneHit != null) stoneHit.Play();
            Debug.Log("dk");
        }
        else{
            if(sparks != null) sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if(stoneHit != null) stoneHit.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        timer = 0f;
        active = true;
    }

    void Update(){
        if(!active) return;

        timer += Time.deltaTime;
        if(timer >= lifetime){
            active = false;
            if(UniversalPool.Instance != null)
                UniversalPool.Instance.Release(this);
        }
    }

    void OnDisable(){
        active = false;

        if(slash != null) slash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if(sparks != null) sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if(stoneHit != null) stoneHit.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}