using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.InputSystem;
using NaughtyAttributes;

public class CinemachineMouseDeadZone : MonoBehaviour
{
    public enum CameraMoveMode { DeadZone, RightMouseDrag }

    [Header("MODE")]
    [SerializeField] private CameraMoveMode moveMode = CameraMoveMode.DeadZone;

    [Header("REFERENCES")]
    [SerializeField] private CinemachineOrbitalFollow orbitalFollow;

    [Header("DEAD ZONE")]
    [SerializeField, Range(0f, 0.9f)] private float deadZoneHalfWidthPercent = 0.14f;
    [SerializeField, Range(0f, 0.9f)] private float deadZoneHalfHeightPercent = 0.14f;
    [SerializeField, Range(0.01f, 1f)] private float maxInputWidthPercent = 0.9f;
    [SerializeField, Range(0.01f, 1f)] private float maxInputHeightPercent = 0.9f;
    [SerializeField] private bool showDeadZoneGizmo = true;
    [SerializeField] private Color deadZoneColor = new Color(1f, 1f, 1f, 0.25f);

    [Header("MOUSE ROTATION")]
    [SerializeField] private float horizontalSpeed = 120f;
    [SerializeField] private float verticalSpeed = 90f;
    [SerializeField] private bool invertVertical;

    [Header("RIGHT MOUSE DRAG")]
    [SerializeField] private float dragHorizontalSpeed = 0.25f;
    [SerializeField] private float dragVerticalSpeed = 0.25f;

    [Header("ARROW ROTATION")]
    [SerializeField] private bool enableArrowKeys = true;
    [SerializeField] private float arrowKeySpeed = 90f;

    [Header("FREEZE")]
    [ReadOnly] public bool isFrozen;
    [ReadOnly] public bool isMouseDriving;
    [ReadOnly] public bool isDragging;
    [ReadOnly] public float defaultHorizontal;
    [ReadOnly] public float defaultVertical;

    private bool hasCapturedDefault;
    private Vector2 lastDragPosition;

    void Start() => CaptureDefault();

    public void CaptureDefault(){
        if(orbitalFollow == null) return;
        defaultHorizontal = orbitalFollow.HorizontalAxis.Value;
        defaultVertical = orbitalFollow.VerticalAxis.Value;
        hasCapturedDefault = true;
    }

    public void SetOrbitFrozen(bool frozen) => isFrozen = frozen;
    public void SetMoveMode(CameraMoveMode mode) => moveMode = mode;
    public CameraMoveMode MoveMode => moveMode;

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
        if(orbitalFollow == null) return;

        float dt = Time.deltaTime;

        if(moveMode == CameraMoveMode.DeadZone) TickDeadZone(dt);
        else                                    TickRightMouseDrag(dt);
    }

    #region DEAD ZONE MODE
    void TickDeadZone(float dt){
        if(TryGetMouseInput(out float mouseHorizontal, out float mouseVertical)){
            isMouseDriving = true;
            ApplyAxes(mouseHorizontal, mouseVertical, dt);
            return;
        }

        isMouseDriving = false;

        if(enableArrowKeys && TryGetArrowInput(out float arrowHorizontal, out float arrowVertical))
            ApplyAxes(arrowHorizontal, arrowVertical, dt);
    }

    bool TryGetMouseInput(out float horizontal, out float vertical){
        horizontal = 0f;
        vertical = 0f;

        if(Mouse.current == null) return false;

        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Vector2 mousePosition = Mouse.current.position.ReadValue();

        if(mousePosition.x < 0f || mousePosition.x > Screen.width) return false;
        if(mousePosition.y < 0f || mousePosition.y > Screen.height) return false;

        Vector2 offset = mousePosition - screenCenter;
        offset.x = Mathf.Clamp(offset.x, -screenCenter.x, screenCenter.x);
        offset.y = Mathf.Clamp(offset.y, -screenCenter.y, screenCenter.y);

        float halfW = deadZoneHalfWidthPercent * Screen.width;
        float halfH = deadZoneHalfHeightPercent * Screen.height;
        float maxW = maxInputWidthPercent * Screen.width;
        float maxH = maxInputHeightPercent * Screen.height;

        float absX = Mathf.Abs(offset.x);
        float absY = Mathf.Abs(offset.y);

        if(absX <= halfW && absY <= halfH) return false;

        float strengthX = Mathf.InverseLerp(halfW, maxW, absX);
        float strengthY = Mathf.InverseLerp(halfH, maxH, absY);

        horizontal = Mathf.Sign(offset.x) * strengthX;
        vertical = Mathf.Sign(offset.y) * strengthY;

        if(invertVertical) vertical *= -1f;

        return true;
    }
    #endregion

    #region RIGHT MOUSE DRAG MODE
    void TickRightMouseDrag(float dt){
        if(Mouse.current == null){
            isMouseDriving = false;
            isDragging = false;
            return;
        }

        bool rightPressed = Mouse.current.rightButton.isPressed;
        Vector2 mousePosition = Mouse.current.position.ReadValue();

        if(!rightPressed){
            isDragging = false;
            isMouseDriving = false;
            lastDragPosition = mousePosition;
            return;
        }

        if(!isDragging){
            isDragging = true;
            isMouseDriving = true;
            lastDragPosition = mousePosition;
            return;
        }

        Vector2 delta = mousePosition - lastDragPosition;
        lastDragPosition = mousePosition;

        if(delta.sqrMagnitude < 0.0001f) return;

        float horizontal = delta.x * dragHorizontalSpeed;
        float vertical = delta.y * dragVerticalSpeed;

        if(invertVertical) vertical *= -1f;

        ApplyAxesRaw(horizontal, vertical);
    }
    #endregion

    bool TryGetArrowInput(out float horizontal, out float vertical){
        horizontal = 0f;
        vertical = 0f;

        if(Keyboard.current == null) return false;

        if(Keyboard.current.leftArrowKey.isPressed) horizontal -= 1f;
        if(Keyboard.current.rightArrowKey.isPressed) horizontal += 1f;
        if(Keyboard.current.downArrowKey.isPressed) vertical -= 1f;
        if(Keyboard.current.upArrowKey.isPressed) vertical += 1f;

        if(invertVertical) vertical *= -1f;

        return horizontal != 0f || vertical != 0f;
    }

    void ApplyAxes(float horizontalInput, float verticalInput, float dt){
        float hSpeed = isMouseDriving ? horizontalSpeed : arrowKeySpeed;
        float vSpeed = isMouseDriving ? verticalSpeed : arrowKeySpeed;

        ApplyAxesRaw(horizontalInput * hSpeed * dt, verticalInput * vSpeed * dt);
    }

    void ApplyAxesRaw(float horizontalDelta, float verticalDelta){
        var horizontalAxis = orbitalFollow.HorizontalAxis;
        var verticalAxis = orbitalFollow.VerticalAxis;

        horizontalAxis.Value += horizontalDelta;
        verticalAxis.Value += verticalDelta;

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
        if(moveMode != CameraMoveMode.DeadZone) return;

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