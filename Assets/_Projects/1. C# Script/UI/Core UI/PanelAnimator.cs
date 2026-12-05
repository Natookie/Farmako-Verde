using UnityEngine;
using NaughtyAttributes;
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
    [Header("STAGGER")]
    [SerializeField] private float staggerDelay = 0.05f;

    [Header("DEBUG")]
    [SerializeField] private bool debugPreview = false;

    private readonly List<IPanelAnimatable> children = new List<IPanelAnimatable>();

    void Awake(){
        CacheChildren();
    }

    void OnEnable(){
        if(debugPreview) return;
        PlayEnter();
    }

    void OnDisable(){
        if(debugPreview) return;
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
        for(int i = 0; i < children.Count; i++){
            var child = children[i];
            child.SnapToOriginal();
            float delay = staggerDelay * i;
            if(delay <= 0f) child.AnimateToTarget();
            else StartCoroutine(DelayedCall(delay, child.AnimateToTarget));
        }
    }

    public void PlayExit(){
        for(int i = 0; i < children.Count; i++){
            var child = children[i];
            float delay = staggerDelay * i;
            if(delay <= 0f) child.AnimateToOriginal();
            else StartCoroutine(DelayedCall(delay, child.AnimateToOriginal));
        }
    }

    public void SnapAllToOriginal(){
        foreach(var child in children) child.SnapToOriginal();
    }

    public void SnapAllToTarget(){
        foreach(var child in children) child.SnapToTarget();
    }

    System.Collections.IEnumerator DelayedCall(float delay, System.Action cb){
        yield return new WaitForSecondsRealtime(delay);
        cb?.Invoke();
    }

    #region EDITOR HELPERS
    [Button("SHOW TARGET")]
    public void ShowTarget(){
        debugPreview = true;
        CacheChildren();
        foreach(var child in children) child.SnapToTarget();
    }

    [Button("SHOW ORIGINAL")]
    public void ShowOriginal(){
        debugPreview = true;
        CacheChildren();
        foreach(var child in children) child.SnapToOriginal();
    }

    [Button("REFRESH CHILDREN")]
    public void RefreshChildren(){
        CacheChildren();
    }

    public void ClearDebugPreview(){
        debugPreview = false;
    }
    #endregion
}