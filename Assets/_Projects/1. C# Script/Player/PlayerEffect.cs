using UnityEngine;
using NaughtyAttributes;
using UnityEngine.Video;

public class PlayerEffect : MonoBehaviour
{
    public static PlayerEffect Instance { get; private set; }

    [Header("FLOOR TRANSITION")]
    [SerializeField] private ParticleSystem floorTransitionPrefab;
    [SerializeField] private Vector3 floorTransitionOffset = Vector3.zero;
    [SerializeField] private float floorTransitionLifetime = 5f;
    [SerializeField] private GameObject playerLight;

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool isPlayingFloorTransition;

    private ParticleSystem activeTransition;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    void Start() => playerLight.SetActive(true);

    public void PlayFloorTransition(){
        if(floorTransitionPrefab == null) return;

        if(activeTransition != null){
            Destroy(activeTransition.gameObject);
            activeTransition = null;
        }

        Vector3 spawnPos = transform.position + floorTransitionOffset;

        ParticleSystem ps = Instantiate(floorTransitionPrefab, spawnPos, Quaternion.identity);
        ps.Play();

        activeTransition = ps;
        isPlayingFloorTransition = true;
        
        Destroy(ps.gameObject, floorTransitionLifetime);
        playerLight.SetActive(true);
    }

    void Update(){
        if(activeTransition == null && isPlayingFloorTransition)
            isPlayingFloorTransition = false;
    }
}