using UnityEngine;
using Unity.Cinemachine;
using NaughtyAttributes;
using System.Collections;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CinemachineCamera))]
public class CameraController : MonoBehaviour
{
    public static CameraController Instance { get; private set; }

    [Header("SHAKE")]
    [SerializeField] private CinemachineBasicMultiChannelPerlin noise;
    [SerializeField] private float defaultShakeDuration = 0.25f;
    [SerializeField] private float defaultShakeMagnitude = 0.5f;
    [Space(10)]
    [SerializeField] private AnimationCurve shakeFalloff = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);

    [Header("HIT STOP")]
    [SerializeField] private float defaultHitStopDuration = 0.05f;
    [SerializeField] private float defaultHitStopScale = 0f;

    [Header("OFFSET")]
    [SerializeField] private float defaultOffsetLerpSpeed = 5f;

    [Header("REFERENCES")]
    [SerializeField] private Camera thisCamera;
    [SerializeField] private CinemachineCamera cinemachineCamera;
    [SerializeField] private CinemachineOrbitCameraControl orbitalCamera;
    [SerializeField] private CinemachineRotationComposer rotationComposer;
    [Space(10)]
    [SerializeField] private CanvasGroup overlay;

    public CinemachineOrbitCameraControl OrbitalCamera => orbitalCamera;

    private float shakeTimer;
    private float shakeDuration;
    private float shakeMagnitude;
    private Coroutine hitStopCoroutine;
    private Coroutine flashCoroutine;

    private Vector3 targetOffset;
    private Vector3 currentOffset;
    private float offsetLerpSpeed;

    private bool offsetFrozen;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        if(cinemachineCamera == null) cinemachineCamera = GetComponent<CinemachineCamera>();
        if(noise == null) noise = GetComponent<CinemachineBasicMultiChannelPerlin>();

        if(noise != null){
            noise.AmplitudeGain = 0f;
            noise.FrequencyGain = 1f;
        }

        if(rotationComposer != null){
            currentOffset = rotationComposer.TargetOffset;
            targetOffset = currentOffset;
            offsetLerpSpeed = defaultOffsetLerpSpeed;
        }
    }

    void Start(){
        if(SettingManager.Instance != null) SettingManager.Instance.ApplyCameraControl();
    }

    void Update(){
        HandleShake();
        HandleOffset();
    }

    #region TARGET
    public void SetCinemachineTarget(Transform target){
        if(cinemachineCamera == null || target == null) return;
        cinemachineCamera.Follow = target;
    }
    #endregion

    #region OFFSET
    public void SetTargetOffset(Vector3 offset) => SetTargetOffset(offset, defaultOffsetLerpSpeed);
    public void SetTargetOffset(Vector3 offset, float lerpSpeed){
        targetOffset = offset;
        offsetLerpSpeed = Mathf.Max(0.01f, lerpSpeed);
    }
    public void SetTargetOffsetInstant(Vector3 offset){
        targetOffset = offset;
        currentOffset = offset;

        if(rotationComposer != null){
            var composer = rotationComposer;
            composer.TargetOffset = currentOffset;
            rotationComposer = composer;
        }
    }
    public void ResetTargetOffset() => SetTargetOffset(Vector3.zero);
    void HandleOffset(){
        if(rotationComposer == null) return;
        if(Vector3.SqrMagnitude(currentOffset - targetOffset) < 0.0001f) return;
        if(offsetFrozen) return;

        currentOffset = Vector3.Lerp(currentOffset, targetOffset, offsetLerpSpeed * Time.deltaTime);

        if(Vector3.SqrMagnitude(currentOffset - targetOffset) < 0.0001f) currentOffset = targetOffset;

        var composer = rotationComposer;
        composer.TargetOffset = currentOffset;
        rotationComposer = composer;
    }

    public void FreezeOffset(bool frozen){
        offsetFrozen = frozen;
        if(frozen){
            targetOffset = currentOffset;
            offsetLerpSpeed = 0f;
        }
    }
    #endregion

    #region SHAKE
    [Button("DEBUG SHAKE")]
    public void Shake() => Shake(defaultShakeDuration, defaultShakeMagnitude);
    public void Shake(float duration, float magnitude){
        if(noise == null) return;

        if(shakeTimer > 0f && magnitude < shakeMagnitude) return;

        shakeDuration = Mathf.Max(0.01f, duration);
        shakeMagnitude = magnitude;
        shakeTimer = shakeDuration;
    }
    void HandleShake(){
        if(noise == null) return;

        if(shakeTimer <= 0f) return;

        shakeTimer -= Time.deltaTime;

        if(shakeTimer <= 0f){
            noise.AmplitudeGain = 0f;
            return;
        }

        float t = 1f - (shakeTimer / shakeDuration);
        float falloff = shakeFalloff.Evaluate(t);
        noise.AmplitudeGain = shakeMagnitude * falloff;
    }
    #endregion

    #region HIT FRAME
    public void HitStop() => HitStop(defaultHitStopDuration, defaultHitStopScale);
    public void HitStop(float duration, float timeScale){
        if(hitStopCoroutine != null) StopCoroutine(hitStopCoroutine);
        Flash();
        hitStopCoroutine = StartCoroutine(HitStopRoutine(duration, timeScale));
    }
    IEnumerator HitStopRoutine(float duration, float timeScale){
        float originalScale = Time.timeScale;
        float originalFixedDelta = Time.fixedDeltaTime;

        Time.timeScale = Mathf.Clamp01(timeScale);
        Time.fixedDeltaTime = originalFixedDelta * Time.timeScale;

        yield return new WaitForSecondsRealtime(duration);

        Time.timeScale = originalScale;
        Time.fixedDeltaTime = originalFixedDelta;

        hitStopCoroutine = null;
    }

    public void Flash() => Flash(defaultHitStopDuration/3f);
    public void Flash(float duration){
        if(flashCoroutine != null) StopCoroutine(flashCoroutine);
        flashCoroutine = StartCoroutine(FlashRoutine(duration));
    }
    IEnumerator FlashRoutine(float duration){
        float half = duration * 0.5f;

        float t = 0f;
        while(t < half){
            t += Time.unscaledDeltaTime;
            overlay.alpha = Mathf.Lerp(0f, 1f, Mathf.Clamp01(t / half));
            yield return null;
        }

        t = 0f;
        while(t < half){
            t += Time.unscaledDeltaTime;
            overlay.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(t / half));
            yield return null;
        }

        overlay.alpha = 0f;
        flashCoroutine = null;
    }
    #endregion

    #region OCCLUSION
    public void SetOcclusionCulling(bool enabled){
        if(thisCamera != null) thisCamera.useOcclusionCulling = enabled;
    }
    #endregion
}