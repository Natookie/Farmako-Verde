using UnityEngine;
using UnityEngine.InputSystem;
using NaughtyAttributes;

public class PlayerDirectionSprite : MonoBehaviour
{
    public enum Mode { SpriteSwap, Rotate }

    [Header("MODE")]
    [SerializeField] private Mode mode = Mode.SpriteSwap;

    [Header("SPRITES (Clockwise from East)")]
    [Tooltip("Order: E, SE, S, SW, W, NW, N, NE")]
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

    private float lastAngle;
    private float rotateVelocity;

    void Awake(){
        spriteRenderer ??= GetComponent<SpriteRenderer>();
        if(playerRoot == null) playerRoot = transform.parent != null ? transform.parent : transform;
    }

    void Update(){
        if(Mouse.current == null) return;

        Vector3 mouseScreen = Mouse.current.position.ReadValue();
        mouseScreen.z = 0f;
        Vector3 mouseWorld = Camera.main.ScreenToWorldPoint(mouseScreen);

        Vector2 origin = playerRoot != null ? (Vector2)playerRoot.position : (Vector2)transform.position;
        aimDirection = ((Vector2)mouseWorld - origin);
        if(aimDirection.sqrMagnitude < 0.0001f) return;
        aimDirection.Normalize();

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
            if(deltaToBoundary < flickerBufferDegrees && currentDirectionIndex >= 0){
                return;
            }

            currentDirectionIndex = newIndex;
            if(spriteRenderer != null && directionSprites[currentDirectionIndex] != null)
                spriteRenderer.sprite = directionSprites[currentDirectionIndex];
        }
    }

    void ApplyRotation(){
        float target = currentAngle + rotationOffset;
        float smoothed = Mathf.SmoothDampAngle(transform.eulerAngles.z, target, ref rotateVelocity, rotateSmoothTime);
        transform.rotation = Quaternion.Euler(0f, 0f, smoothed);
    }

    public int CurrentDirectionIndex => currentDirectionIndex;
}