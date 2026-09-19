using UnityEngine;
using NaughtyAttributes;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    [Header("SPEEDS")]
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float sprintSpeed = 10f;
    [SerializeField] private float dashSpeed = 15f;

    [Header("TIMING")]
    [SerializeField] private float dashDuration = 0.2f;
    [SerializeField] private float sprintTransitionTime = 0.1f;
    [SerializeField] private float dashTransitionTime = 0.15f;
    [SerializeField] private float decelerationTime = 0.2f;

    [Header("QUICK DEBUG")]
    [ReadOnly] public bool isDashing;
    [ReadOnly] public bool isSprinting;
    [ReadOnly] public bool isTransitioningFromDash;
    [ReadOnly] public bool isDecelerating;
    [ReadOnly] public float currentSpeed;

    private Rigidbody2D rb;
    private Vector2 movementInput;
    private Vector2 dashDirection;
    private float dashTimer;
    private float sprintTransitionTimer;
    private float dashTransitionTimer;
    private float decelerationTimer;

    public bool IsInvincible => isDashing;

    void Awake(){
        rb = GetComponent<Rigidbody2D>();
        currentSpeed = runSpeed;
    }

    public void SetInput(Vector2 input) => movementInput = input;

    public void TryStartDash(Vector2 direction){
        if(isDashing) return;
        isDashing = true;
        isTransitioningFromDash = false;
        isDecelerating = false;
        dashTimer = dashDuration;
        sprintTransitionTimer = sprintTransitionTime;
        isSprinting = false;
        dashDirection = direction;
    }

    public void Tick(float dt){
        if(isDashing){
            dashTimer -= dt;
            if(dashTimer <= 0f){
                isDashing = false;
                if(movementInput != Vector2.zero){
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
            if(movementInput == Vector2.zero){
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
            if(decelerationTimer <= 0f || movementInput != Vector2.zero){
                isDecelerating = false;
                decelerationTimer = 0f;
            }
        }
    }

    public void StopSprint(){
        if(isSprinting){
            isSprinting = false;
            isTransitioningFromDash = false;
            sprintTransitionTimer = 0f;
            dashTransitionTimer = 0f;
            if(movementInput == Vector2.zero) {
                isDecelerating = true;
                decelerationTimer = decelerationTime;
            }
        }
    }

    public void ApplyMovement(){
        if(isDashing){
            rb.linearVelocity = dashDirection * dashSpeed;
            return;
        }

        float targetSpeed = runSpeed;

        if(isDecelerating){
            float p = decelerationTimer > 0f ? decelerationTimer / decelerationTime : 0f;
            targetSpeed = Mathf.Lerp(0f, currentSpeed, p);
            Vector2 dir = rb.linearVelocity.normalized;
            if(rb.linearVelocity.magnitude > 0.1f) rb.linearVelocity = dir * targetSpeed;
            else rb.linearVelocity = Vector2.zero;
            return;
        }

        if(isTransitioningFromDash){
            float p = dashTransitionTimer > 0f ? 1f - (dashTransitionTimer / dashTransitionTime) : 1f;
            targetSpeed = Mathf.Lerp(dashSpeed, sprintSpeed, p);
        }
        else if(isSprinting) targetSpeed = sprintSpeed;

        if(movementInput != Vector2.zero){
            if(sprintTransitionTimer > 0f && isSprinting && !isTransitioningFromDash){
                float p = 1f - (sprintTransitionTimer / sprintTransitionTime);
                targetSpeed = Mathf.Lerp(runSpeed, sprintSpeed, p);
            }

            rb.linearVelocity = movementInput.normalized * targetSpeed;
            currentSpeed = rb.linearVelocity.magnitude;
        }
        else{
            if(!isDecelerating && rb.linearVelocity.magnitude > 0.1f){
                isDecelerating = true;
                decelerationTimer = decelerationTime;
            }
            rb.linearVelocity = Vector2.zero;
        }
    }

    public bool IsSprinting => isSprinting;
}