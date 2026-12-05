using UnityEngine;

public class PetFollower : MonoBehaviour
{
    [Header("TARGET")]
    [SerializeField] private Transform player;

    [Header("ORBIT")]
    [SerializeField] private float orbitRadius = 1.5f;
    [SerializeField] private float orbitHeight = 0.5f;
    [SerializeField] private float followSmoothTime = 0.25f;

    [Header("ROAM")]
    [SerializeField] private bool roam = true;
    [SerializeField] private float wanderAmplitude = 45f;
    [SerializeField] private Vector2 wanderIntervalRange = new Vector2(1.5f, 3.5f);
    [SerializeField] private float wanderSmoothTime = 0.6f;

    [Header("ANIMATION")]
    [SerializeField] private PlayerAnimation animationComponent;

    private float petAngle;
    private float petAngleVelocity;
    private float wanderOffset;
    private float wanderVelocity;
    private float wanderTarget;
    private float wanderTimer;
    private Vector3 lastPosition;

    void Start(){
        if(player == null && GameManager.Instance != null && GameManager.Instance.Player != null)
            player = GameManager.Instance.Player.transform;

        if(player != null){
            float playerYaw = player.eulerAngles.y;
            petAngle = playerYaw + 180f;
            transform.position = ComputeArcPosition(petAngle);
        }

        lastPosition = transform.position;
        PickNewWanderTarget();
    }

    void Update(){
        if(player == null) return;

        float playerYaw = player.eulerAngles.y;
        float behindAngle = playerYaw + 180f;

        UpdateWander();

        float desiredAngle = behindAngle + wanderOffset;

        petAngle = Mathf.SmoothDampAngle(petAngle, desiredAngle, ref petAngleVelocity, followSmoothTime);

        Vector3 targetPos = ComputeArcPosition(petAngle);
        transform.position = targetPos;

        if(animationComponent != null){
            float speed = (transform.position - lastPosition).magnitude / Mathf.Max(0.0001f, Time.deltaTime);
            animationComponent.ExternalSpeed = speed;
        }

        lastPosition = transform.position;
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

    Vector3 ComputeArcPosition(float angleDeg){
        float rad = angleDeg * Mathf.Deg2Rad;
        Vector3 offset = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * orbitRadius;
        return player.position + offset + Vector3.up * orbitHeight;
    }
}