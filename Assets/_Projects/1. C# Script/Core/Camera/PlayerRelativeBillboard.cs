using UnityEngine;
using NaughtyAttributes;

public class PlayerRelativeBillboard : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private float billboardSmoothTime = 0.05f;

    [Header("FACING")]
    [SerializeField] private bool facePlayer = true;
    [SerializeField] private bool flipInsteadOfRotate = true;

    [Header("SORTING")]
    [SerializeField] private float orderScale = 100f;
    [SerializeField] private int baseOrder = 0;
    [SerializeField] private bool dynamicSorting = true;

    [Header("QUICK DEBUG")]
    [ReadOnly] public float targetYaw;
    [ReadOnly] public bool facingRight;
    [ReadOnly] public int currentSortingOrder;

    private float yawVelocity;
    private SpriteRenderer sr;
    private Transform cachedPlayer;

    void Awake(){
        sr = GetComponent<SpriteRenderer>();
    }

    void OnEnable(){
        if(CameraBasis.Camera == null && Camera.main != null)
            CameraBasis.SetCamera(Camera.main.transform);
    }

    void LateUpdate(){
        CameraBasis.Refresh();
        targetYaw = CameraBasis.Yaw;

        float currentY = transform.eulerAngles.y;
        float smoothedY = Mathf.SmoothDampAngle(currentY, targetYaw, ref yawVelocity, billboardSmoothTime);

        transform.rotation = Quaternion.Euler(0f, smoothedY, 0f);

        if(facePlayer) UpdateFacing();

        if(dynamicSorting && CameraBasis.Camera != null){
            float depth = Vector3.Dot(transform.position - CameraBasis.Camera.position, CameraBasis.Camera.forward);
            currentSortingOrder = baseOrder + Mathf.RoundToInt(-depth * orderScale);
            sr.sortingOrder = currentSortingOrder;
        }
    }

    void UpdateFacing(){
        Transform player = ResolvePlayer();
        if(player == null) return;

        Vector3 dir = player.position - transform.position;
        dir.y = 0f;
        if(dir.sqrMagnitude < 0.0001f) return;

        dir.Normalize();
        float localX = Vector3.Dot(dir, CameraBasis.Right);
        facingRight = localX >= 0f;

        if(flipInsteadOfRotate){
            sr.flipX = !facingRight;
        }
    }

    Transform ResolvePlayer(){
        if(cachedPlayer != null) return cachedPlayer;
        if(GameManager.Instance != null && GameManager.Instance.Player != null)
            cachedPlayer = GameManager.Instance.Player.transform;
        return cachedPlayer;
    }
}