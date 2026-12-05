using UnityEngine;
using NaughtyAttributes;
using System.Collections;
using System.Collections.Generic;

public interface IPanelAnimatable
{
    Vector2 OriginalPosition { get; }
    Vector3 OriginalScale    { get; }
    Vector2 TargetPosition   { get; }
    Vector3 TargetScale      { get; }
    float   AnimDuration     { get; }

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

    [Header("DEBUG")]
    [SerializeField] private bool debugPreview = false;

    private readonly List<IPanelAnimatable> children = new List<IPanelAnimatable>();
    private bool closing;

    void Awake(){
        CacheChildren();
    }

    void OnEnable(){
        closing = false;
        if(debugPreview) return;
        PlayEnter();
    }

    void OnDisable(){
        if(debugPreview) return;
        if(closing) return;
        if(exitMode == ExitMode.FreezeInPlace) return;
        SnapAllToOriginal();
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

        if(enterMode == EnterMode.SnapToTarget){
            SnapAllToTarget();
            return;
        }

        bool fromOriginal = enterMode == EnterMode.AnimateFromOriginal;

        for(int i = 0; i < children.Count; i++){
            var child = children[i];
            if(fromOriginal) child.SnapToOriginal();
            float delay = staggerDelay * i;
            if(delay <= 0f) child.AnimateToTarget();
            else StartCoroutine(DelayedCall(delay, child.AnimateToTarget));
        }
    }

    public void PlayExit(){
        if(exitMode == ExitMode.FreezeInPlace) return;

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
            StartCoroutine(DisableAfterExit());
        }
        else{
            if(exitMode == ExitMode.SnapToOriginal) SnapAllToOriginal();
            gameObject.SetActive(false);
        }
    }

    IEnumerator DisableAfterExit(){
        float maxTime = 0f;
        for(int i = 0; i < children.Count; i++){
            float t = staggerDelay * i + children[i].AnimDuration;
            if(t > maxTime) maxTime = t;
        }

        yield return new WaitForSecondsRealtime(maxTime);

        if(closing) gameObject.SetActive(false);
    }

    public void SnapAllToOriginal(){
        foreach(var child in children) child.SnapToOriginal();
    }

    public void SnapAllToTarget(){
        foreach(var child in children) child.SnapToTarget();
    }

    IEnumerator DelayedCall(float delay, System.Action cb){
        yield return new WaitForSecondsRealtime(delay);
        cb?.Invoke();
    }

    #region EDITOR HELPERS
    [Button("SHOW TARGET")]
    public void ShowTarget(){
        debugPreview = true;
        closing = false;
        CacheChildren();

        if(!Application.isPlaying || enterMode == EnterMode.SnapToTarget){
            foreach(var child in children) child.SnapToTarget();
            return;
        }

        StopAllCoroutines();
        bool fromOriginal = enterMode == EnterMode.AnimateFromOriginal;

        for(int i = 0; i < children.Count; i++){
            var child = children[i];
            if(fromOriginal) child.SnapToOriginal();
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
            return;
        }

        StopAllCoroutines();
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