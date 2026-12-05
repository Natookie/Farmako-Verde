using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private Transform visual;

    [Header("SPEED")]
    [SerializeField] private float walkSpeedThreshold = 0.1f;
    [SerializeField] private float maxSpeed = 10f;

    [Header("ROTATION")]
    [SerializeField] private float rotAmplitude = 8f;
    [SerializeField] private float rotFrequency = 6f;

    [Header("BOB")]
    [SerializeField] private float bobAmplitude = 0.08f;
    [SerializeField] private float bobFrequencyMultiplier = 2f;

    [Header("SCALE")]
    [SerializeField] private float scaleAmplitude = 0.06f;
    [SerializeField] private float scaleSquash = 0.5f;

    [Header("SMOOTHING")]
    [SerializeField] private float blendSpeed = 10f;

    private float phase;
    private float blend;
    private Vector3 baseVisualPosition;
    private Vector3 baseVisualScale;

    public float ExternalSpeed { get; set; } = -1f;

    void Awake(){
        if(movement == null) movement = GetComponentInParent<PlayerMovement>();
        if(visual == null) visual = transform;

        baseVisualPosition = visual.localPosition;
        baseVisualScale = visual.localScale;
    }

    void LateUpdate(){
        float speed = GetSpeed();
        float speedFactor = Mathf.Clamp01(speed / Mathf.Max(0.01f, maxSpeed));
        float moving = speed > walkSpeedThreshold ? 1f : 0f;

        blend = Mathf.Lerp(blend, moving, Time.deltaTime * blendSpeed);

        if(moving > 0f)
            phase += Time.deltaTime * rotFrequency * Mathf.Max(0.2f, speedFactor);

        if(phase > Mathf.PI * 2f) phase -= Mathf.PI * 2f;

        float rotZ = Mathf.Sin(phase) * rotAmplitude * blend;
        float bobY = Mathf.Abs(Mathf.Sin(phase * bobFrequencyMultiplier)) * bobAmplitude * blend;
        float squash = Mathf.Cos(phase * bobFrequencyMultiplier) * scaleAmplitude * blend;

        visual.localRotation = Quaternion.Euler(0f, 0f, rotZ);
        visual.localPosition = baseVisualPosition + new Vector3(0f, bobY, 0f);

        Vector3 scale = baseVisualScale;
        scale.y = baseVisualScale.y * (1f + squash);
        scale.x = baseVisualScale.x * (1f - squash * scaleSquash);
        visual.localScale = scale;
    }

    float GetSpeed(){
        if(ExternalSpeed >= 0f) return ExternalSpeed;
        return movement != null ? movement.FlatSpeed : 0f;
    }
}