using UnityEngine;
using NaughtyAttributes;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour, ISpeedProvider
{
    [Header("RUNTIME STATS")]
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float sprintSpeed = 10f;
    [SerializeField] private float dashSpeed = 15f;

    [Header("TIMING")]
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float sprintTransitionTime = 0.1f;
    [SerializeField] private float dashTransitionTime = 0.15f;
    [SerializeField] private float decelerationTime = 0.2f;

    [Header("GROUND")]
    [SerializeField] private LayerMask groundMask = ~0;
    [SerializeField] private float groundRayHeight = 0.1f;
    [SerializeField] private float groundRayDistance = 0.3f;
    [SerializeField] private float minFallDistanceForPuff = 0.5f;

    [Header("REFERENCES")]
    [SerializeField] private Transform cameraTransform;

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool isDashing;
    [ReadOnly] public bool isSprinting;
    [ReadOnly] public bool isTransitioningFromDash;
    [ReadOnly] public bool isDecelerating;
    [ReadOnly] public float currentSpeed;
    [ReadOnly] public bool isGrounded;
    [ReadOnly] public float lastFallDistance;

    public event System.Action<float, Vector3> OnLanded;

    private Rigidbody rb;
    private Vector3 movementInput;
    private Vector3 dashDirection;
    private Vector3 cameraForward;
    private Vector3 cameraRight;
    private float dashTimer;
    private float sprintTransitionTimer;
    private float dashTransitionTimer;
    private float decelerationTimer;
    private bool wasGrounded;
    private float fallStartY;

    public bool IsInvincible => isDashing;
    public bool IsSprinting => isSprinting;
    public float FlatSpeed => rb != null ? new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude : 0f;

    [Button("Load Base Stats", EButtonEnableMode.Always)]
    public void LoadBaseStats(){
        if(GameAssets.Instance == null || GameAssets.Instance.playerStats == null) return;

        PlayerStats s = GameAssets.Instance.playerStats;
        runSpeed = s.runSpeed;
        sprintSpeed = s.sprintSpeed;
        dashSpeed = s.dashSpeed;
    }

    void Awake(){
        rb = GetComponent<Rigidbody>();
        if(cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        LoadBaseStats();
        currentSpeed = runSpeed;
        fallStartY = transform.position.y;
        CacheCameraBasis();
    }

    void CacheCameraBasis(){
        if(cameraTransform == null){
            cameraForward = Vector3.forward;
            cameraRight = Vector3.right;
            return;
        }

        cameraForward = cameraTransform.forward;
        cameraForward.y = 0f;
        if(cameraForward.sqrMagnitude < 0.0001f) cameraForward = Vector3.forward;
        else cameraForward.Normalize();

        cameraRight = cameraTransform.right;
        cameraRight.y = 0f;
        if(cameraRight.sqrMagnitude < 0.0001f) cameraRight = Vector3.right;
        else cameraRight.Normalize();
    }

    public void SetInput(Vector2 input) => SetInput(new Vector3(input.x, 0f, input.y));
    public void SetInput(Vector3 input){
        input.y = 0f;
        CacheCameraBasis();
        Vector3 world = cameraForward * input.z + cameraRight * input.x;
        movementInput = world.sqrMagnitude > 0.0001f ? world.normalized : Vector3.zero;
    }

    public void TryStartDash(Vector2 direction) => TryStartDash(new Vector3(direction.x, 0f, direction.y));
    public void TryStartDash(Vector3 direction){
        if(isDashing) return;

        CacheCameraBasis();

        Vector3 world;

        if(movementInput != Vector3.zero){
            world = movementInput;
        }
        else{
            direction.y = 0f;
            if(direction.sqrMagnitude < 0.0001f) return;
            world = cameraForward * direction.z + cameraRight * direction.x;
            if(world.sqrMagnitude < 0.0001f) return;
        }

        isDashing = true;
        isTransitioningFromDash = false;
        isDecelerating = false;
        dashTimer = dashDuration;
        sprintTransitionTimer = sprintTransitionTime;
        isSprinting = false;
        dashDirection = world.normalized;
    }

    public void Tick(float dt){
        TickLanding();

        if(isDashing){
            dashTimer -= dt;
            if(dashTimer <= 0f){
                isDashing = false;
                if(movementInput != Vector3.zero){
                    isSprinting = true;
                    isTransitioningFromDash = true;
                    dashTransitionTimer = dashTransitionTime;
                    sprintTransitionTimer = sprintTransitionTime;
                }
            }
        }

        if(isTransitioningFromDash){
            dashTransitionTimer -= dt;
            if(dashTransitionTimer <= 0f){
                isTransitioningFromDash = false;
                dashTransitionTimer = 0f;
            }
        }

        if(isSprinting){
            if(movementInput == Vector3.zero){
                isSprinting = false;
                isTransitioningFromDash = false;
                sprintTransitionTimer = 0f;
                dashTransitionTimer = 0f;
                isDecelerating = true;
                decelerationTimer = decelerationTime;
            }
            else{
                sprintTransitionTimer -= dt;
                if(sprintTransitionTimer <= 0f) sprintTransitionTimer = 0f;
            }
        }

        if(isDecelerating){
            decelerationTimer -= dt;
            if(decelerationTimer <= 0f || movementInput != Vector3.zero){
                isDecelerating = false;
                decelerationTimer = 0f;
            }
        }
    }

    void TickLanding(){
        bool grounded = Physics.Raycast(
            transform.position + Vector3.up * groundRayHeight,
            Vector3.down,
            out RaycastHit hit,
            groundRayHeight + groundRayDistance,
            groundMask,
            QueryTriggerInteraction.Ignore);

        isGrounded = grounded;

        if(!grounded){
            if(wasGrounded) fallStartY = transform.position.y;
        }
        else if(!wasGrounded){
            float fallDistance = fallStartY - hit.point.y;
            lastFallDistance = fallDistance;
            if(fallDistance >= minFallDistanceForPuff)
                OnLanded?.Invoke(fallDistance, hit.point);
        }

        wasGrounded = grounded;
    }

    public void StopSprint(){
        if(isSprinting){
            isSprinting = false;
            isTransitioningFromDash = false;
            sprintTransitionTimer = 0f;
            dashTransitionTimer = 0f;
            if(movementInput == Vector3.zero) {
                isDecelerating = true;
                decelerationTimer = decelerationTime;
            }
        }
    }

    public void ApplyMovement(){
        if(isDashing){
            rb.linearVelocity = new Vector3(dashDirection.x * dashSpeed, rb.linearVelocity.y, dashDirection.z * dashSpeed);
            return;
        }

        float targetSpeed = runSpeed;

        if(isDecelerating){
            float p = decelerationTimer > 0f ? decelerationTimer / decelerationTime : 0f;
            targetSpeed = Mathf.Lerp(0f, currentSpeed, p);
            Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if(flatVel.magnitude > 0.1f){
                Vector3 dir = flatVel.normalized;
                rb.linearVelocity = new Vector3(dir.x * targetSpeed, rb.linearVelocity.y, dir.z * targetSpeed);
            }
            else rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        if(isTransitioningFromDash){
            float p = dashTransitionTimer > 0f ? 1f - (dashTransitionTimer / dashTransitionTime) : 1f;
            targetSpeed = Mathf.Lerp(dashSpeed, sprintSpeed, p);
        }
        else if(isSprinting) targetSpeed = sprintSpeed;

        if(movementInput != Vector3.zero){
            if(sprintTransitionTimer > 0f && isSprinting && !isTransitioningFromDash){
                float p = 1f - (sprintTransitionTimer / sprintTransitionTime);
                targetSpeed = Mathf.Lerp(runSpeed, sprintSpeed, p);
            }

            rb.linearVelocity = new Vector3(movementInput.x * targetSpeed, rb.linearVelocity.y, movementInput.z * targetSpeed);
            currentSpeed = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude;
        }
        else{
            if(!isDecelerating && new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z).magnitude > 0.1f){
                isDecelerating = true;
                decelerationTimer = decelerationTime;
            }
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }

    void OnDrawGizmosSelected(){
        Vector3 origin = transform.position + Vector3.up * groundRayHeight;
        Vector3 down = origin + Vector3.down * (groundRayHeight + groundRayDistance);

        bool hit = Physics.Raycast(origin, Vector3.down, out RaycastHit hitInfo, groundRayHeight + groundRayDistance, groundMask, QueryTriggerInteraction.Ignore);

        Gizmos.color = hit ? new Color(0.2f, 1f, 0.2f, 0.9f) : new Color(1f, 0.2f, 0.2f, 0.9f);
        Gizmos.DrawLine(origin, down);

        if(hit){
            Gizmos.color = new Color(0.2f, 1f, 0.2f, 1f);
            Gizmos.DrawWireSphere(hitInfo.point, 0.05f);
        }
    }

    float ISpeedProvider.FlatSpeed => FlatSpeed;
}