using UnityEngine;
using NaughtyAttributes;

public class WobbleAnimator : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private MonoBehaviour speedProviderSource;
    [SerializeField] private Transform visual;

    [Header("SPEED")]
    [SerializeField] private float walkSpeedThreshold = 0.1f;
    [SerializeField] private float maxSpeed = 10f;

    [Header("TOGGLES")]
    [SerializeField] private bool doRotate = true;
    [SerializeField] private bool doBob = true;
    [SerializeField] private bool doSquash = true;

    [Header("ROTATION")]
    [ShowIf("doRotate")] [SerializeField] private float rotAmplitude = 8f;
    [ShowIf("doRotate")] [SerializeField] private float rotFrequency = 6f;
    [ShowIf("doRotate")] [SerializeField] private bool rotateAroundY = false;

    [Header("BOB")]
    [ShowIf("doBob")] [SerializeField] private float bobAmplitude = 0.08f;
    [ShowIf("doBob")] [SerializeField] private float bobFrequencyMultiplier = 2f;

    [Header("SCALE")]
    [ShowIf("doSquash")] [SerializeField] private float scaleAmplitude = 0.06f;
    [ShowIf("doSquash")] [SerializeField] private float scaleSquash = 0.5f;

    [Header("SMOOTHING")]
    [SerializeField] private float blendSpeed = 10f;

    private ISpeedProvider speedProvider;
    private float phase;
    private float blend;
    private Vector3 baseVisualPosition;
    private Vector3 baseVisualScale;
    private Quaternion baseVisualRotation;

    void Awake(){
        speedProvider = speedProviderSource as ISpeedProvider;
        if(speedProvider == null) speedProvider = GetComponentInParent<ISpeedProvider>();
        if(visual == null) visual = transform;

        baseVisualPosition = visual.localPosition;
        baseVisualScale = visual.localScale;
        baseVisualRotation = visual.localRotation;
    }

    void LateUpdate(){
        if(speedProvider == null) return;

        float speed = speedProvider.FlatSpeed;
        float speedFactor = Mathf.Clamp01(speed / Mathf.Max(0.01f, maxSpeed));
        float moving = speed > walkSpeedThreshold ? 1f : 0f;

        blend = Mathf.Lerp(blend, moving, Time.deltaTime * blendSpeed);

        if(moving > 0f){
            float freq = doRotate ? rotFrequency : (doBob ? rotFrequency : 1f);
            phase += Time.deltaTime * freq * Mathf.Max(0.2f, speedFactor);
        }

        if(phase > Mathf.PI * 2f) phase -= Mathf.PI * 2f;

        float sin = Mathf.Sin(phase);
        float cos = Mathf.Cos(phase * bobFrequencyMultiplier);

        if(doRotate){
            float rotZ = sin * rotAmplitude * blend;
            Vector3 euler = rotateAroundY
                ? new Vector3(0f, rotZ, 0f)
                : new Vector3(0f, 0f, rotZ);
            visual.localRotation = baseVisualRotation * Quaternion.Euler(euler);
        }

        if(doBob){
            float bobY = Mathf.Abs(sin) * bobAmplitude * blend;
            visual.localPosition = baseVisualPosition + new Vector3(0f, bobY, 0f);
        }

        if(doSquash){
            float squash = cos * scaleAmplitude * blend;
            Vector3 scale = baseVisualScale;
            scale.y = baseVisualScale.y * (1f + squash);
            scale.x = baseVisualScale.x * (1f - squash * scaleSquash);
            visual.localScale = scale;
        }
    }
}