using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.InputSystem;
using NaughtyAttributes;

public class CinemachineMouseDeadZone : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private CinemachineOrbitalFollow orbitalFollow;

    [Header("DEAD ZONE")]
    [SerializeField, Range(0f, 0.9f)] private float deadZoneHalfWidthPercent = 0.14f;
    [SerializeField, Range(0f, 0.9f)] private float deadZoneHalfHeightPercent = 0.14f;
    [SerializeField, Range(0.01f, 1f)] private float maxInputWidthPercent = 0.9f;
    [SerializeField, Range(0.01f, 1f)] private float maxInputHeightPercent = 0.9f;
    [SerializeField] private bool showDeadZoneGizmo = true;
    [SerializeField] private Color deadZoneColor = new Color(1f, 1f, 1f, 0.25f);

    [Header("CAMERA ROTATION")]
    [SerializeField] private float horizontalSpeed = 120f;
    [SerializeField] private float verticalSpeed = 90f;
    [SerializeField] private bool invertVertical;

    [Header("FREEZE")]
    [ReadOnly] public bool isFrozen;
    [ReadOnly] public float defaultHorizontal;
    [ReadOnly] public float defaultVertical;

    private bool hasCapturedDefault;

    void Start() => CaptureDefault();

    public void CaptureDefault(){
        if(orbitalFollow == null) return;
        defaultHorizontal = orbitalFollow.HorizontalAxis.Value;
        defaultVertical = orbitalFollow.VerticalAxis.Value;
        hasCapturedDefault = true;
    }

    public void SetOrbitFrozen(bool frozen) => isFrozen = frozen;

    public void ResetToDefault(){
        if(orbitalFollow == null) return;
        if(!hasCapturedDefault) CaptureDefault();

        var horizontalAxis = orbitalFollow.HorizontalAxis;
        var verticalAxis = orbitalFollow.VerticalAxis;

        horizontalAxis.Value = defaultHorizontal;
        verticalAxis.Value = defaultVertical;

        orbitalFollow.HorizontalAxis = horizontalAxis;
        orbitalFollow.VerticalAxis = verticalAxis;
    }

    void Update(){
        if(isFrozen) return;
        if(orbitalFollow == null || Mouse.current == null) return;

        float halfW = deadZoneHalfWidthPercent * Screen.width;
        float halfH = deadZoneHalfHeightPercent * Screen.height;
        float maxW = maxInputWidthPercent * Screen.width;
        float maxH = maxInputHeightPercent * Screen.height;

        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Vector2 offset = mousePosition - screenCenter;

        float absX = Mathf.Abs(offset.x);
        float absY = Mathf.Abs(offset.y);

        if(absX <= halfW && absY <= halfH) return;

        float strengthX = Mathf.InverseLerp(halfW, maxW, absX);
        float strengthY = Mathf.InverseLerp(halfH, maxH, absY);

        float horizontalInput = Mathf.Sign(offset.x) * strengthX;
        float verticalInput = Mathf.Sign(offset.y) * strengthY;

        if(invertVertical) verticalInput *= -1f;

        float dt = Time.deltaTime;

        var horizontalAxis = orbitalFollow.HorizontalAxis;
        var verticalAxis = orbitalFollow.VerticalAxis;

        horizontalAxis.Value += horizontalInput * horizontalSpeed * dt;
        verticalAxis.Value += verticalInput * verticalSpeed * dt;

        if(horizontalAxis.Wrap){
            float range = horizontalAxis.Range.y - horizontalAxis.Range.x;
            if(range > 0f)
                horizontalAxis.Value = Mathf.Repeat(horizontalAxis.Value - horizontalAxis.Range.x, range) + horizontalAxis.Range.x;
        }
        else horizontalAxis.Value = Mathf.Clamp(horizontalAxis.Value, horizontalAxis.Range.x, horizontalAxis.Range.y);

        verticalAxis.Value = Mathf.Clamp(verticalAxis.Value, verticalAxis.Range.x, verticalAxis.Range.y);

        orbitalFollow.HorizontalAxis = horizontalAxis;
        orbitalFollow.VerticalAxis = verticalAxis;
    }

    void OnGUI(){
        if(!showDeadZoneGizmo) return;
        if(isFrozen) return;

        float halfW = deadZoneHalfWidthPercent * Screen.width;
        float halfH = deadZoneHalfHeightPercent * Screen.height;
        float maxW = maxInputWidthPercent * Screen.width;
        float maxH = maxInputHeightPercent * Screen.height;

        Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 centerGui = new Vector2(center.x, Screen.height - center.y);

        Color prev = GUI.color;

        GUI.color = deadZoneColor;
        DrawRect(centerGui, halfW, halfH);

        GUI.color = new Color(deadZoneColor.r, deadZoneColor.g, deadZoneColor.b, deadZoneColor.a * 0.6f);
        DrawRect(centerGui, maxW, maxH);

        GUI.color = prev;
    }

    void DrawRect(Vector2 center, float halfW, float halfH){
        float left = center.x - halfW;
        float right = center.x + halfW;
        float top = center.y - halfH;
        float bottom = center.y + halfH;

        DrawLine(new Vector2(left, top), new Vector2(right, top));
        DrawLine(new Vector2(right, top), new Vector2(right, bottom));
        DrawLine(new Vector2(right, bottom), new Vector2(left, bottom));
        DrawLine(new Vector2(left, bottom), new Vector2(left, top));
    }

    void DrawLine(Vector2 a, Vector2 b){
        Vector2 dir = b - a;
        float length = dir.magnitude;
        if(length <= 0f) return;

        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        Matrix4x4 matrix = GUI.matrix;
        GUIUtility.RotateAroundPivot(angle, a);
        GUI.DrawTexture(new Rect(a.x, a.y, length, 1f), Texture2D.whiteTexture);
        GUI.matrix = matrix;
    }
}