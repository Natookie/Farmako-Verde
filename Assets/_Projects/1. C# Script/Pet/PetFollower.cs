using UnityEngine;
using NaughtyAttributes;

public class PetFollower : MonoBehaviour
{
    [Header("TARGET")]
    [SerializeField] private Transform player;
    [SerializeField] private PlayerDirectionSprite playerDirection;
    [SerializeField] private Transform orbitAnchor;

    [Header("ORBIT")]
    [SerializeField] private float orbitRadius = 1.5f;
    [SerializeField] private float followSmoothTime = 0.25f;

    [Header("GROUND")]
    [SerializeField] private float groundOffset = 0.05f;
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float groundRaycastHeight = 5f;
    [SerializeField] private float groundRaycastDistance = 20f;
    [SerializeField] private float maxGroundStepUp = 0.75f;
    [SerializeField] private float maxGroundStepDown = 100f;
    [SerializeField] private float groundYSmoothTime = 0.12f;

    [Header("FALLOFF")]
    [SerializeField] private float groundFalloffSpeed = 4f;
    [SerializeField] private float fallbackFloorY = float.NaN;

    [Header("ROAM")]
    [SerializeField] private bool roam = true;
    [SerializeField] private float wanderAmplitude = 120f;
    [SerializeField] private Vector2 wanderIntervalRange = new Vector2(1.5f, 3.5f);
    [SerializeField] private float wanderSmoothTime = 0.6f;

    [Header("GIZMOS")]
    [SerializeField] private bool showPetGizmos = true;

    [Header("QUICK DEBUG")]
    [ReadOnly] public float petAngle;
    [ReadOnly] public float behindAngle;
    [ReadOnly] public float wanderOffset;
    [ReadOnly] public Vector3 targetPosition;
    [ReadOnly] public float currentGroundY;
    [ReadOnly] public bool hasGroundHit;
    [ReadOnly] public bool isFallingOff;

    private float petAngleVelocity;
    private float wanderVelocity;
    private float wanderTarget;
    private float wanderTimer;
    private float lastAimYaw;

    private float groundYVelocity;
    private bool hasGroundY;
    private Vector3 lastPlayerPos;
    private Vector3 lastOrbitPos;
    private float resolvedFallbackY;

    void Start(){
        if(player == null && GameManager.Instance != null && GameManager.Instance.Player != null)
            player = GameManager.Instance.Player.transform;

        if(playerDirection == null && player != null)
            playerDirection = player.GetComponentInChildren<PlayerDirectionSprite>();

        if(orbitAnchor == null && playerDirection != null)
            orbitAnchor = playerDirection.transform;

        if(orbitAnchor == null) orbitAnchor = player;

        resolvedFallbackY = ResolveFallbackFloorY();

        if(player != null){
            lastAimYaw = player.eulerAngles.y;
            petAngle = lastAimYaw + 180f;
            lastPlayerPos = player.position;

            Vector3 anchorPos = orbitAnchor != null ? orbitAnchor.position : player.position;
            Vector3 flat = ComputeFlatOrbitPosition(petAngle, anchorPos);

            float initialY = ResolveGroundY(flat, player.position);
            if(initialY == float.NegativeInfinity) initialY = resolvedFallbackY;

            currentGroundY = initialY;
            hasGroundY = true;

            flat.y = currentGroundY + groundOffset;
            lastOrbitPos = flat;
            transform.position = flat;
        }

        PickNewWanderTarget();
    }

    void Update(){
        if(player == null) return;

        Vector3 playerPos = player.position;
        Vector3 anchorPos = orbitAnchor != null ? orbitAnchor.position : playerPos;

        UpdateAimYaw();
        UpdateWander();

        behindAngle = lastAimYaw + 180f;
        float desiredAngle = behindAngle + wanderOffset;
        petAngle = Mathf.SmoothDampAngle(petAngle, desiredAngle, ref petAngleVelocity, followSmoothTime);

        Vector3 flat = ComputeFlatOrbitPosition(petAngle, anchorPos);

        bool playerMoved = (playerPos - lastPlayerPos).sqrMagnitude > 0.000001f;
        bool orbitMoved = (flat - lastOrbitPos).sqrMagnitude > 0.0004f;

        if(playerMoved || orbitMoved || !hasGroundY){
            float resolved = ResolveGroundY(flat, playerPos);
            hasGroundHit = resolved != float.NegativeInfinity;
            isFallingOff = !hasGroundHit;

            if(hasGroundHit){
                currentGroundY = Mathf.SmoothDamp(currentGroundY, resolved, ref groundYVelocity, groundYSmoothTime);
            }
            else{
                currentGroundY -= groundFalloffSpeed * Time.deltaTime;
                if(currentGroundY < resolvedFallbackY) currentGroundY = resolvedFallbackY;
                groundYVelocity = 0f;
            }
        }
        else{
            currentGroundY = Mathf.SmoothDamp(currentGroundY, currentGroundY, ref groundYVelocity, groundYSmoothTime);
        }

        flat.y = currentGroundY + groundOffset;
        targetPosition = flat;
        transform.position = targetPosition;

        lastPlayerPos = playerPos;
        lastOrbitPos = flat;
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

    Vector3 ComputeFlatOrbitPosition(float angleDeg, Vector3 anchorPos){
        float rad = angleDeg * Mathf.Deg2Rad;
        return new Vector3(
            anchorPos.x + Mathf.Sin(rad) * orbitRadius,
            anchorPos.y,
            anchorPos.z + Mathf.Cos(rad) * orbitRadius
        );
    }

    float ResolveGroundY(Vector3 flatPosition, Vector3 playerPos){
        Vector3 origin = new Vector3(flatPosition.x, playerPos.y + groundRaycastHeight, flatPosition.z);

        if(Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundRaycastDistance, groundMask, QueryTriggerInteraction.Ignore)){
            float candidateY = hit.point.y;

            if(!hasGroundY) return candidateY;

            float delta = candidateY - currentGroundY;

            if(delta > maxGroundStepUp) return currentGroundY;
            if(delta < -maxGroundStepDown) return currentGroundY;

            return candidateY;
        }

        Vector3 playerOrigin = new Vector3(playerPos.x, playerPos.y + groundRaycastHeight, playerPos.z);

        if(Physics.Raycast(playerOrigin, Vector3.down, out RaycastHit playerHit, groundRaycastDistance, groundMask, QueryTriggerInteraction.Ignore)){
            float candidateY = playerHit.point.y;

            if(!hasGroundY) return candidateY;

            float delta = candidateY - currentGroundY;

            if(delta > maxGroundStepUp) return currentGroundY;
            if(delta < -maxGroundStepDown) return currentGroundY;

            return candidateY;
        }

        return float.NegativeInfinity;
    }

    float ResolveFallbackFloorY(){
        if(!float.IsNaN(fallbackFloorY)) return fallbackFloorY;

        if(playerDirection != null){
            Renderer r = playerDirection.GetComponentInChildren<Renderer>();
            if(r != null) return r.bounds.min.y;
        }

        if(player != null){
            Renderer r = player.GetComponentInChildren<Renderer>();
            if(r != null) return r.bounds.min.y;
            return player.position.y;
        }

        return transform.position.y;
    }

    #region GIZMOS
    void OnDrawGizmos(){
        if(!showPetGizmos) return;
        if(player == null) return;

        Vector3 anchorPos = orbitAnchor != null ? orbitAnchor.position : player.position;
        DrawOrbitCircle(anchorPos);
    }

    void OnDrawGizmosSelected(){
        if(!showPetGizmos) return;
        if(player == null) return;

        Vector3 playerPos = player.position;
        Vector3 anchorPos = orbitAnchor != null ? orbitAnchor.position : playerPos;
        Vector3 flat = ComputeFlatOrbitPosition(petAngle, anchorPos);

        Gizmos.color = new Color(0.2f, 0.8f, 1f, 1f);
        Gizmos.DrawWireSphere(targetPosition, 0.12f);

        Gizmos.color = new Color(1f, 0.6f, 0.2f, 1f);
        Gizmos.DrawLine(targetPosition, targetPosition + Vector3.up * 0.3f);

        DrawGroundRayPet(flat, playerPos);
        DrawGroundRayPlayer(playerPos);
        DrawGroundLevel();
        DrawAimArrow(anchorPos);
        DrawStepBands(anchorPos);
        DrawFalloffState();
    }

    void DrawOrbitCircle(Vector3 center){
        Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.35f);
        int segments = 48;
        Vector3 prev = center + new Vector3(orbitRadius, 0f, 0f);
        for(int i = 1; i <= segments; i++){
            float a = (i / (float)segments) * Mathf.PI * 2f;
            Vector3 next = center + new Vector3(Mathf.Cos(a) * orbitRadius, 0f, Mathf.Sin(a) * orbitRadius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }

    void DrawGroundRayPet(Vector3 flat, Vector3 playerPos){
        Vector3 origin = new Vector3(flat.x, playerPos.y + groundRaycastHeight, flat.z);
        Vector3 down = origin + Vector3.down * groundRaycastDistance;

        bool hit = Physics.Raycast(origin, Vector3.down, out RaycastHit hitInfo, groundRaycastDistance, groundMask, QueryTriggerInteraction.Ignore);

        Gizmos.color = hit ? new Color(0.2f, 1f, 0.2f, 0.9f) : new Color(1f, 0.2f, 0.2f, 0.9f);
        Gizmos.DrawLine(origin, down);

        if(hit){
            Gizmos.color = new Color(0.2f, 1f, 0.2f, 1f);
            Gizmos.DrawWireSphere(hitInfo.point, 0.08f);
        }
    }

    void DrawGroundRayPlayer(Vector3 playerPos){
        Vector3 origin = new Vector3(playerPos.x, playerPos.y + groundRaycastHeight, playerPos.z);
        Vector3 down = origin + Vector3.down * groundRaycastDistance;

        bool hit = Physics.Raycast(origin, Vector3.down, out RaycastHit hitInfo, groundRaycastDistance, groundMask, QueryTriggerInteraction.Ignore);

        Gizmos.color = hit ? new Color(1f, 1f, 0.2f, 0.9f) : new Color(1f, 0.2f, 0.2f, 0.9f);
        Gizmos.DrawLine(origin, down);

        if(hit){
            Gizmos.color = new Color(1f, 1f, 0.2f, 1f);
            Gizmos.DrawWireSphere(hitInfo.point, 0.08f);
        }
    }

    void DrawGroundLevel(){
        if(!Application.isPlaying) return;

        float y = currentGroundY + groundOffset;
        Vector3 p = transform.position;
        Vector3 left = new Vector3(p.x - 0.4f, y, p.z);
        Vector3 right = new Vector3(p.x + 0.4f, y, p.z);

        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.8f);
        Gizmos.DrawLine(left, right);
    }

    void DrawAimArrow(Vector3 anchorPos){
        if(playerDirection == null) return;

        Vector2 aim = playerDirection.aimDirection;
        if(aim.sqrMagnitude < 0.0001f) return;

        Vector3 aimWorld = new Vector3(aim.x, 0f, aim.y).normalized;

        Gizmos.color = new Color(0.2f, 0.5f, 1f, 0.9f);
        Gizmos.DrawRay(anchorPos + Vector3.up * 0.1f, aimWorld * orbitRadius);

        Gizmos.color = new Color(1f, 0.4f, 0.4f, 0.9f);
        Gizmos.DrawRay(anchorPos + Vector3.up * 0.1f, -aimWorld * orbitRadius);
    }

    void DrawStepBands(Vector3 anchorPos){
        if(!Application.isPlaying) return;
        if(!hasGroundY) return;

        float upY = currentGroundY + maxGroundStepUp;
        float downY = currentGroundY - maxGroundStepDown;

        Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.6f);
        DrawFlatCircle(new Vector3(anchorPos.x, upY, anchorPos.z), orbitRadius * 0.6f);

        Gizmos.color = new Color(1f, 0.4f, 0.4f, 0.6f);
        DrawFlatCircle(new Vector3(anchorPos.x, downY, anchorPos.z), orbitRadius * 0.6f);
    }

    void DrawFalloffState(){
        if(!Application.isPlaying) return;
        if(!isFallingOff) return;

        Gizmos.color = new Color(1f, 0.2f, 0.2f, 1f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.down * 0.6f);

        Gizmos.color = new Color(1f, 0.6f, 0.2f, 1f);
        Gizmos.DrawWireSphere(new Vector3(transform.position.x, resolvedFallbackY, transform.position.z), 0.1f);
    }

    void DrawFlatCircle(Vector3 center, float radius){
        int segments = 32;
        Vector3 prev = center + new Vector3(radius, 0f, 0f);
        for(int i = 1; i <= segments; i++){
            float a = (i / (float)segments) * Mathf.PI * 2f;
            Vector3 next = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
    #endregion
}