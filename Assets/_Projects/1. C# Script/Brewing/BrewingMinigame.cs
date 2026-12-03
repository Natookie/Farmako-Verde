using UnityEngine;
using UnityEngine.InputSystem;
using Nova;
using NaughtyAttributes;

public class BrewingMinigame : MonoBehaviour
{
    public static BrewingMinigame Instance { get; private set; }

    [Header("REFERENCES")]
    [SerializeField] private GameObject root;
    [SerializeField] private UIBlock2D track;
    [SerializeField] private UIBlock2D pointer;
    [SerializeField] private UIBlock2D targetZone;

    [Header("SETTINGS")]
    [SerializeField] private float pointerSpeed = 300f;
    [SerializeField] private float zoneSizeMin = 25f;
    [SerializeField] private float zoneSizeMax = 145f;
    [SerializeField] private float zoneSpawnBuffer = 20f;
    [SerializeField] private float missFreezeDuration = 0.15f;

    private float freezeTimer;

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool isActive;
    [ReadOnly] public float pointerPosition;
    [ReadOnly] public bool pointerMovingRight = true;
    [ReadOnly] public bool isPointerInZone;
    [ReadOnly] public float currentZoneSize;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        if(root != null) root.SetActive(false);
    }

    void Update(){
        if(!isActive) return;
        Tick();
    }

    public void StartMinigame(){
        if(BrewingManager.Instance == null) return;
        if(!BrewingManager.Instance.isBrewing) return;

        isActive = true;
        pointerPosition = 0f;
        pointerMovingRight = true;

        RandomizeZone();

        if(root != null) root.SetActive(true);
    }

    public void StopMinigame(){
        isActive = false;
        if(root != null) root.SetActive(false);
    }

    void Tick(){
        if(track == null || pointer == null) return;

        if(freezeTimer > 0f){
            freezeTimer -= Time.deltaTime;
            isPointerInZone = CheckHit();

            if(Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                BrewingManager.Instance.RegisterMiss();

            return;
        }

        float trackWidth = track.Size.X.Value;
        float pointerWidth = pointer.Size.X.Value;
        float maxPointerX = trackWidth - pointerWidth;
        if(maxPointerX <= 0f) return;

        if(pointerMovingRight) pointerPosition += pointerSpeed * Time.deltaTime;
        else pointerPosition -= pointerSpeed * Time.deltaTime;

        if(pointerPosition >= maxPointerX){
            pointerPosition = maxPointerX;
            pointerMovingRight = false;
        }
        else if(pointerPosition <= 0f){
            pointerPosition = 0f;
            pointerMovingRight = true;
        }

        pointer.Position.X = pointerPosition;

        isPointerInZone = CheckHit();

        if(Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame){
            if(isPointerInZone){
                BrewingManager.Instance.RegisterHit();
                pointerMovingRight = !pointerMovingRight;
                RandomizeZone();
            }
            else{
                BrewingManager.Instance.RegisterMiss();
                freezeTimer = missFreezeDuration;
            }
        }
    }

    bool CheckHit(){
        if(targetZone == null || pointer == null) return false;

        float pointerLeft = pointer.Position.X.Value;
        float pointerRight = pointerLeft + pointer.Size.X.Value;

        float zoneLeft = targetZone.Position.X.Value;
        float zoneRight = zoneLeft + targetZone.Size.X.Value;

        return pointerLeft < zoneRight && pointerRight > zoneLeft;
    }

    void RandomizeZone(){
        if(track == null || targetZone == null || pointer == null) return;

        float trackWidth = track.Size.X.Value;
        if(trackWidth <= 0f) return;

        float newZoneWidth = Random.Range(zoneSizeMin, zoneSizeMax);
        if(newZoneWidth > trackWidth) newZoneWidth = trackWidth;
        targetZone.Size.X = newZoneWidth;
        currentZoneSize = newZoneWidth;

        float maxZoneX = trackWidth - newZoneWidth;
        if(maxZoneX <= 0f){
            targetZone.Position.X = 0f;
            return;
        }

        float pointerLeft = pointer.Position.X.Value;
        float pointerRight = pointerLeft + pointer.Size.X.Value;

        float zoneMin;
        float zoneMax;

        if(pointerMovingRight){
            zoneMin = pointerRight + zoneSpawnBuffer;
            zoneMax = maxZoneX;
        }
        else{
            zoneMin = 0f;
            zoneMax = pointerLeft - newZoneWidth - zoneSpawnBuffer;
        }

        if(zoneMax < zoneMin){
            zoneMin = 0f;
            zoneMax = maxZoneX;
        }

        targetZone.Position.X = Random.Range(zoneMin, zoneMax);
    }
}