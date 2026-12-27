using UnityEngine;
using NaughtyAttributes;
using System.Collections;
using System.Collections.Generic;
using Nova;

public interface IPanelAnimatable
{
    Vector2 OriginalPosition { get; }
    Vector3 OriginalScale    { get; }
    Vector2 TargetPosition   { get; }
    Vector3 TargetScale      { get; }
    float   AnimDuration     { get; }
    float   ExitDuration     { get; }

    void CaptureOriginals();
    void CaptureTargets();
    void SnapToOriginal();
    void SnapToTarget();
    void AnimateToTarget();
    void AnimateToOriginal();
}

public class PanelAnimator : MonoBehaviour
{
    public enum EnterMode
    {
        SnapToTarget,
        AnimateFromOriginal,
        AnimateFromCurrent
    }

    public enum ExitMode
    {
        SnapToOriginal,
        AnimateToOriginal,
        FreezeInPlace
    }

    [Header("STAGGER")]
    [SerializeField] private float staggerDelay = 0.05f;

    [Header("BEHAVIOR")]
    [SerializeField] private EnterMode enterMode = EnterMode.AnimateFromOriginal;
    [SerializeField] private ExitMode exitMode = ExitMode.AnimateToOriginal;

    [Header("FADE")]
    [SerializeField] private ClipMask clipMask;
    [SerializeField] private bool fadeOnEnter = true;
    [SerializeField] private bool fadeOnExit = true;
    [SerializeField] private float fadeDuration = 0.2f;
    [SerializeField, Range(0f, 1f)] private float fadeFrom = 0f;
    [SerializeField, Range(0f, 1f)] private float fadeTo = 1f;

    [Header("DEBUG")]
    [SerializeField] private bool debugPreview = false;

    private readonly List<IPanelAnimatable> children = new List<IPanelAnimatable>();
    private bool closing;
    private Coroutine exitRoutine;

    private AnimationHandle fadeHandle;

    void Awake(){
        if(clipMask == null) clipMask = GetComponent<ClipMask>();
        CacheChildren();
    }

    void OnEnable(){
        closing = false;
        if(debugPreview) return;
        PlayEnter();
    }

    void OnDisable(){
        fadeHandle.Cancel();
        if(debugPreview) return;
        if(closing) return;
        if(exitMode == ExitMode.FreezeInPlace) return;
        SnapAllToOriginal();
    }

    void OnDestroy(){
        fadeHandle.Cancel();
        if(exitRoutine != null){
            StopCoroutine(exitRoutine);
            exitRoutine = null;
        }
    }

    void CacheChildren(){
        children.Clear();
        var found = GetComponentsInChildren<MonoBehaviour>(false);
        foreach(var mb in found){
            if(mb == this) continue;
            if(mb is IPanelAnimatable animatable)
                children.Add(animatable);
        }
    }

    public void PlayEnter(){
        closing = false;

        if(exitRoutine != null){
            StopCoroutine(exitRoutine);
            exitRoutine = null;
        }

        if(enterMode == EnterMode.SnapToTarget){
            SnapAllToTarget();
            return;
        }

        if(fadeOnEnter) AnimateFade(fadeFrom, fadeTo);

        bool fromOriginal = enterMode == EnterMode.AnimateFromOriginal;

        for(int i = 0; i < children.Count; i++){
            var child = children[i];
            if(fromOriginal && !IsChildAtTarget(child))
                child.SnapToOriginal();
            float delay = staggerDelay * i;
            if(delay <= 0f) child.AnimateToTarget();
            else StartCoroutine(DelayedCall(delay, child.AnimateToTarget));
        }
    }

    public void PlayExit(){
        if(exitMode == ExitMode.FreezeInPlace) return;

        if(fadeOnExit) AnimateFade(fadeTo, fadeFrom);

        if(exitMode == ExitMode.SnapToOriginal){
            SnapAllToOriginal();
            return;
        }

        for(int i = 0; i < children.Count; i++){
            var child = children[i];
            float delay = staggerDelay * i;
            if(delay <= 0f) child.AnimateToOriginal();
            else StartCoroutine(DelayedCall(delay, child.AnimateToOriginal));
        }
    }

    public void CloseAndDisable(){
        if(!gameObject.activeInHierarchy){
            if(exitMode != ExitMode.FreezeInPlace) SnapAllToOriginal();
            gameObject.SetActive(false);
            return;
        }

        if(closing) return;
        closing = true;

        if(exitMode == ExitMode.AnimateToOriginal){
            PlayExit();
            if(exitRoutine != null) StopCoroutine(exitRoutine);
            exitRoutine = StartCoroutine(DisableAfterExit());
        }
        else{
            if(exitMode == ExitMode.SnapToOriginal) SnapAllToOriginal();
            gameObject.SetActive(false);
        }
    }

    IEnumerator DisableAfterExit(){
        float maxTime = 0f;
        for(int i = 0; i < children.Count; i++){
            float t = staggerDelay * i + children[i].ExitDuration;
            if(t > maxTime) maxTime = t;
        }

        if(fadeOnExit && clipMask != null && fadeDuration > maxTime) maxTime = fadeDuration;

        yield return new WaitForSecondsRealtime(maxTime);

        exitRoutine = null;

        if(closing) gameObject.SetActive(false);
    }

    public void SnapAllToOriginal(){
        foreach(var child in children) child.SnapToOriginal();
        SnapFadeToOriginal();
    }

    public void SnapAllToTarget(){
        foreach(var child in children) child.SnapToTarget();
        SnapFadeToTarget();
    }

    bool IsChildAtTarget(IPanelAnimatable child){
        if(child is PanelItem item) return item.IsAtTarget();
        return false;
    }

    IEnumerator DelayedCall(float delay, System.Action cb){
        yield return new WaitForSecondsRealtime(delay);
        cb?.Invoke();
    }

    #region FADE
    void AnimateFade(float from, float to){
        if(clipMask == null) return;
        fadeHandle.Cancel();

        Color c = clipMask.Tint;
        c.a = from;
        clipMask.Tint = c;

        fadeHandle = new TintAlphaAnimation{
            Mask = clipMask,
            From = from,
            To = to
        }.Run(fadeDuration);
    }

    void SnapFadeToTarget(){
        if(clipMask == null) return;
        fadeHandle.Cancel();
        Color c = clipMask.Tint;
        c.a = fadeTo;
        clipMask.Tint = c;
    }

    void SnapFadeToOriginal(){
        if(clipMask == null) return;
        fadeHandle.Cancel();
        Color c = clipMask.Tint;
        c.a = fadeFrom;
        clipMask.Tint = c;
    }
    #endregion

    #region EDITOR HELPERS
    [Button("SHOW TARGET")]
    public void ShowTarget(){
        debugPreview = true;
        closing = false;
        CacheChildren();

        if(!Application.isPlaying || enterMode == EnterMode.SnapToTarget){
            foreach(var child in children) child.SnapToTarget();
            SnapFadeToTarget();
            return;
        }

        StopAllCoroutines();
        if(fadeOnEnter) AnimateFade(fadeFrom, fadeTo);

        bool fromOriginal = enterMode == EnterMode.AnimateFromOriginal;

        for(int i = 0; i < children.Count; i++){
            var child = children[i];
            if(fromOriginal && !IsChildAtTarget(child))
                child.SnapToOriginal();
            float delay = staggerDelay * i;
            if(delay <= 0f) child.AnimateToTarget();
            else StartCoroutine(DelayedCall(delay, child.AnimateToTarget));
        }
    }

    [Button("SHOW ORIGINAL")]
    public void ShowOriginal(){
        debugPreview = true;
        closing = false;
        CacheChildren();

        if(!Application.isPlaying){
            foreach(var child in children) child.SnapToOriginal();
            SnapFadeToOriginal();
            return;
        }

        StopAllCoroutines();
        if(fadeOnExit) AnimateFade(fadeTo, fadeFrom);

        for(int i = 0; i < children.Count; i++){
            var child = children[i];
            float delay = staggerDelay * i;
            if(delay <= 0f) child.AnimateToOriginal();
            else StartCoroutine(DelayedCall(delay, child.AnimateToOriginal));
        }
    }

    [Button("REFRESH CHILDREN")]
    public void RefreshChildren() => CacheChildren();

    [Button("RESET DEBUG")]
    public void ResetDebug(){
        debugPreview = false;
        closing = false;
        SnapAllToOriginal();
    }
    #endregion
}

public struct TintAlphaAnimation : IAnimation
{
    public ClipMask Mask;
    public float From;
    public float To;

    public void Update(float percentDone){
        if(Mask == null) return;
        Color c = Mask.Tint;
        c.a = Mathf.Lerp(From, To, percentDone);
        Mask.Tint = c;
    }
}