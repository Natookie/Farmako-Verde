using UnityEngine;
using NaughtyAttributes;

public class PetFollower : MonoBehaviour
{
    [Header("TARGET")]
    [SerializeField] private Transform player;
    [SerializeField] private PlayerDirectionSprite playerDirection;

    [Header("ORBIT")]
    [SerializeField] private float orbitRadius = 1.5f;
    [SerializeField] private float followSmoothTime = 0.25f;

    [Header("GROUND")]
    [SerializeField] private float groundOffset = 0.05f;
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float groundRaycastHeight = 5f;
    [SerializeField] private float groundRaycastDistance = 20f;

    [Header("ROAM")]
    [SerializeField] private bool roam = true;
    [SerializeField] private float wanderAmplitude = 120f;
    [SerializeField] private Vector2 wanderIntervalRange = new Vector2(1.5f, 3.5f);
    [SerializeField] private float wanderSmoothTime = 0.6f;

    [Header("QUICK DEBUG")]
    [ReadOnly] public float petAngle;
    [ReadOnly] public float behindAngle;
    [ReadOnly] public float wanderOffset;
    [ReadOnly] public Vector3 targetPosition;

    private float petAngleVelocity;
    private float wanderVelocity;
    private float wanderTarget;
    private float wanderTimer;
    private float lastAimYaw;

    void Start(){
        if(player == null && GameManager.Instance != null && GameManager.Instance.Player != null)
            player = GameManager.Instance.Player.transform;

        if(playerDirection == null && player != null)
            playerDirection = player.GetComponentInChildren<PlayerDirectionSprite>();

        if(player != null){
            lastAimYaw = player.eulerAngles.y;
            petAngle = lastAimYaw + 180f;
            transform.position = ComputeCirclePosition(petAngle);
        }

        PickNewWanderTarget();
    }

    void Update(){
        if(player == null) return;

        UpdateAimYaw();
        UpdateWander();

        behindAngle = lastAimYaw + 180f;
        float desiredAngle = behindAngle + wanderOffset;

        petAngle = Mathf.SmoothDampAngle(petAngle, desiredAngle, ref petAngleVelocity, followSmoothTime);

        targetPosition = ComputeCirclePosition(petAngle);
        transform.position = targetPosition;
    }

    void UpdateAimYaw(){
        if(playerDirection != null){
            Vector2 aim = playerDirection.aimDirection;
            if(aim.sqrMagnitude > 0.0001f){
                lastAimYaw = Mathf.Atan2(aim.x, aim.y) * Mathf.Rad2Deg;
                return;
            }
        }

        lastAimYaw = player.eulerAngles.y;
    }

    void UpdateWander(){
        if(!roam){
            wanderOffset = 0f;
            return;
        }

        wanderTimer -= Time.deltaTime;
        if(wanderTimer <= 0f) PickNewWanderTarget();

        wanderOffset = Mathf.SmoothDampAngle(wanderOffset, wanderTarget, ref wanderVelocity, wanderSmoothTime);
    }

    void PickNewWanderTarget(){
        wanderTarget = Random.Range(-wanderAmplitude, wanderAmplitude);
        wanderTimer = Random.Range(wanderIntervalRange.x, wanderIntervalRange.y);
    }

    Vector3 ComputeCirclePosition(float angleDeg){
        float rad = angleDeg * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * orbitRadius;
        Vector3 flat = player.position + offset;

        float y = ResolveGroundY(flat);
        flat.y = y + groundOffset;
        return flat;
    }

    float ResolveGroundY(Vector3 flatPosition){
        Vector3 origin = flatPosition + Vector3.up * groundRaycastHeight;

        if(Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundRaycastDistance, groundMask, QueryTriggerInteraction.Ignore))
            return hit.point.y;

        return player.position.y;
    }
}