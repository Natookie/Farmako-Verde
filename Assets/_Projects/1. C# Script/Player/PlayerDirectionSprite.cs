using UnityEngine;
using UnityEngine.InputSystem;
using NaughtyAttributes;

[RequireComponent(typeof(CameraRelativeBillboard))]
public class PlayerDirectionSprite : MonoBehaviour
{
    public enum Mode { SpriteSwap, Rotate }

    [Header("MODE")]
    [SerializeField] private Mode mode = Mode.SpriteSwap;

    [Header("SPRITES")]
    [Tooltip("Order: Forward, Forward-Right, Right, Back-Right, Back, Back-Left, Left, Forward-Left")]
    [SerializeField] private Sprite[] directionSprites = new Sprite[8];

    [Header("SETTINGS")]
    [SerializeField] private float rotationOffset = -90f;
    [SerializeField] private float flickerBufferDegrees = 5f;
    [SerializeField] private float rotateSmoothTime = 0.05f;

    [Header("QUICK DEBUG")]
    [ReadOnly] public int currentDirectionIndex;
    [ReadOnly] public float currentAngle;
    [ReadOnly] public Vector2 aimDirection;

    [Header("REFERENCES")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Transform playerRoot;

    private float rotateVelocity;

    void Awake(){
        spriteRenderer ??= GetComponent<SpriteRenderer>();
        if(playerRoot == null) playerRoot = transform.parent != null ? transform.parent : transform;
        if(CameraBasis.Camera == null && Camera.main != null)
            CameraBasis.SetCamera(Camera.main.transform);
    }

    void Update(){
        if(Mouse.current == null || CameraBasis.Camera == null) return;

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
        currentAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;

        if(mode == Mode.SpriteSwap) ApplySpriteSwap();
        else ApplyRotation();
    }

    void ApplySpriteSwap(){
        int count = directionSprites.Length;
        if(count == 0) return;

        float angle360 = (currentAngle + 360f) % 360f;
        float degreesPerSlice = 360f / count;
        int newIndex = Mathf.RoundToInt(angle360 / degreesPerSlice) % count;

        if(newIndex != currentDirectionIndex){
            float boundary = newIndex * degreesPerSlice;
            float deltaToBoundary = Mathf.Abs(Mathf.DeltaAngle(angle360, boundary));
            if(deltaToBoundary < flickerBufferDegrees && currentDirectionIndex >= 0)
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