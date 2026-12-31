using UnityEngine;
using UnityEngine.InputSystem;
using NaughtyAttributes;

[RequireComponent(typeof(CameraRelativeBillboard))]
public class PlayerDirectionSprite : MonoBehaviour
{
    public enum Mode { SpriteSwap, Rotate }

    [Header("MODE")]
    [SerializeField] private Mode mode = Mode.SpriteSwap;

    [Header("DIRECTIONS")]
    [Tooltip("When true, uses 4 cardinal directions (indices 0,2,4,6) and skips diagonals. When false, uses all 8.")]
    [SerializeField] private bool useFourDirections = false;

    [Header("SPRITES")]
    [Tooltip("Order: Forward, Forward-Right, Right, Back-Right, Back, Back-Left, Left, Forward-Left")]
    [SerializeField] private Sprite[] directionSprites = new Sprite[8];

    [Header("SETTINGS")]
    [SerializeField] private float rotationOffset = -90f;
    [SerializeField] private float flickerBufferDegrees = 5f;
    [SerializeField] private float rotateSmoothTime = 0.05f;

    [Header("TPS")]
    [SerializeField] private int backSpriteIndex = 4;

    [Header("QUICK DEBUG")]
    [ReadOnly] public int currentDirectionIndex;
    [ReadOnly] public float currentAngle;
    [ReadOnly] public Vector2 aimDirection;
    [ReadOnly] public Vector2 worldAimDirection;
    [ReadOnly] public bool isTpsMode;

    [Header("REFERENCES")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerRoot;

    private float rotateVelocity;
    private bool hasInitialized;
    private PlayerLogic playerLogic;

    void Awake(){
        spriteRenderer ??= GetComponent<SpriteRenderer>();
        if(playerRoot == null) playerRoot = transform.parent != null ? transform.parent : transform;
        if(CameraBasis.Camera == null && Camera.main != null)
            CameraBasis.SetCamera(Camera.main.transform);

        playerLogic = GetComponentInParent<PlayerLogic>();
    }

    void Update(){
        if(CameraBasis.Camera == null) return;

        isTpsMode = playerLogic != null && playerLogic.IsTpsMode();

        if(isTpsMode){
            ApplyBackFacing();
            return;
        }

        if(Mouse.current == null) return;

        CameraBasis.Refresh();

        Vector3 origin = playerRoot != null ? playerRoot.position : transform.position;
        Plane groundPlane = new Plane(Vector3.up, origin);

        Vector3 mouseScreen = Mouse.current.position.ReadValue();
        Ray ray = CameraBasis.Camera.GetComponent<Camera>().ScreenPointToRay(mouseScreen);

        if(!groundPlane.Raycast(ray, out float distance)) return;
        Vector3 mouseWorld = ray.GetPoint(distance);

        Vector3 dir = mouseWorld - origin;
        dir.y = 0f;
        if(dir.sqrMagnitude < 0.0001f) return;

        Vector3 local = CameraBasis.ToLocal(dir);
        aimDirection = new Vector2(local.x, local.z).normalized;

        Vector3 worldDir = CameraBasis.ToWorld(new Vector3(local.x, 0f, local.z));
        worldAimDirection = new Vector2(worldDir.x, worldDir.z).normalized;

        currentAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;

        if(mode == Mode.SpriteSwap) ApplySpriteSwap();
        else ApplyRotation();
    }

    void ApplyBackFacing(){
        Vector3 camForward = CameraBasis.Camera != null ? CameraBasis.Camera.forward : Vector3.forward;
        camForward.y = 0f;
        if(camForward.sqrMagnitude < 0.0001f) camForward = Vector3.forward;
        camForward.Normalize();

        Vector3 local = CameraBasis.ToLocal(camForward);
        aimDirection = new Vector2(local.x, local.z).normalized;

        worldAimDirection = new Vector2(camForward.x, camForward.z).normalized;

        currentAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;

        if(mode == Mode.SpriteSwap){
            if(spriteRenderer == null || directionSprites.Length == 0) return;

            int idx = Mathf.Clamp(backSpriteIndex, 0, directionSprites.Length - 1);
            if(currentDirectionIndex != idx){
                currentDirectionIndex = idx;
                if(directionSprites[idx] != null)
                    spriteRenderer.sprite = directionSprites[idx];
            }
        }
        else{
            float target = currentAngle + rotationOffset;
            float smoothed = Mathf.SmoothDampAngle(transform.eulerAngles.z, target, ref rotateVelocity, rotateSmoothTime);
            Quaternion yaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Quaternion roll = Quaternion.Euler(0f, 0f, smoothed);
            transform.rotation = yaw * roll;
        }
    }

    void ApplySpriteSwap(){
        int count = directionSprites.Length;
        if(count == 0) return;

        float angle360 = (currentAngle + 360f) % 360f;

        int newIndex;
        float degreesPerSlice;

        if(useFourDirections && count == 8){
            degreesPerSlice = 90f;
            newIndex = (Mathf.RoundToInt(angle360 / degreesPerSlice) * 2) % count;
        }
        else{
            degreesPerSlice = 360f / count;
            newIndex = Mathf.RoundToInt(angle360 / degreesPerSlice) % count;
        }

        if(!hasInitialized){
            currentDirectionIndex = newIndex;
            hasInitialized = true;
            if(spriteRenderer != null && directionSprites[currentDirectionIndex] != null)
                spriteRenderer.sprite = directionSprites[currentDirectionIndex];
            return;
        }

        if(newIndex != currentDirectionIndex){
            float boundary = newIndex * degreesPerSlice;
            float deltaToBoundary = Mathf.Abs(Mathf.DeltaAngle(angle360, boundary));
            if(deltaToBoundary < flickerBufferDegrees)
                return;

            currentDirectionIndex = newIndex;
            if(spriteRenderer != null && directionSprites[currentDirectionIndex] != null)
                spriteRenderer.sprite = directionSprites[currentDirectionIndex];
        }
    }

    void ApplyRotation(){
        float target = currentAngle + rotationOffset;
        float smoothed = Mathf.SmoothDampAngle(transform.eulerAngles.z, target, ref rotateVelocity, rotateSmoothTime);
        Quaternion yaw = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Quaternion roll = Quaternion.Euler(0f, 0f, smoothed);
        transform.rotation = yaw * roll;
    }

    public int CurrentDirectionIndex => currentDirectionIndex;
}