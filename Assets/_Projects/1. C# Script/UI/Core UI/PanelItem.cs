using UnityEngine;
using NaughtyAttributes;
using Nova;

public class PanelItem : MonoBehaviour, IPanelAnimatable
{
    [Header("REFERENCES")]
    [SerializeField] private UIBlock2D block;

    [Header("ANIM")]
    [SerializeField] private float animDuration = 0.3f;

    [Header("LOCKED STATE")]
    [SerializeField] private Vector2 originalPosition;
    [SerializeField] private Vector2 targetPosition;
    [Space(5)]
    [SerializeField] private Vector3 originalScale = Vector3.one;
    [SerializeField] private Vector3 targetScale = Vector3.one;

    private AnimationHandle moveHandle;
    private AnimationHandle scaleHandle;

    public Vector2 OriginalPosition => originalPosition;
    public Vector3 OriginalScale    => originalScale;
    public Vector2 TargetPosition   => targetPosition;
    public Vector3 TargetScale      => targetScale;
    public float   AnimDuration     => animDuration;

    void Reset(){
        if(block == null) block = GetComponent<UIBlock2D>();
    }

    void OnDisable(){
        moveHandle.Cancel();
        scaleHandle.Cancel();
    }

    public void CaptureOriginals(){
        if(block == null) return;
        originalPosition = block.Position.XY.Value;
        originalScale = block.transform.localScale;
    }

    public void CaptureTargets(){
        if(block == null) return;
        targetPosition = block.Position.XY.Value;
        targetScale = block.transform.localScale;
    }

    public void SnapToOriginal(){
        if(block == null) return;
        moveHandle.Cancel();
        scaleHandle.Cancel();
        block.Position.X.Value = originalPosition.x;
        block.Position.Y.Value = originalPosition.y;
        block.transform.localScale = originalScale;
    }

    public void SnapToTarget(){
        if(block == null) return;
        moveHandle.Cancel();
        scaleHandle.Cancel();
        block.Position.X.Value = targetPosition.x;
        block.Position.Y.Value = targetPosition.y;
        block.transform.localScale = targetScale;
    }

    public void AnimateToTarget(){
        if(block == null) return;

        moveHandle.Cancel();
        scaleHandle.Cancel();

        moveHandle = new MoveAnimation{
            Block = block,
            From = block.Position.XY.Value,
            To = targetPosition
        }.Run(animDuration);

        scaleHandle = new LocalScaleAnimation{
            Target = block.transform,
            From = block.transform.localScale,
            To = targetScale
        }.Run(animDuration);
    }

    public void AnimateToOriginal(){
        if(block == null) return;

        moveHandle.Cancel();
        scaleHandle.Cancel();

        moveHandle = new MoveAnimation{
            Block = block,
            From = block.Position.XY.Value,
            To = originalPosition
        }.Run(animDuration);

        scaleHandle = new LocalScaleAnimation{
            Target = block.transform,
            From = block.transform.localScale,
            To = originalScale
        }.Run(animDuration);
    }

    #region LETTER POP
    public void SnapToScale(Vector3 scale){
        if(block == null) return;
        scaleHandle.Cancel();
        block.transform.localScale = scale;
    }

    public void PopIn(){
        if(block == null) return;

        scaleHandle.Cancel();
        block.transform.localScale = Vector3.zero;

        scaleHandle = new LocalScaleAnimation{
            Target = block.transform,
            From = Vector3.zero,
            To = Vector3.one
        }.Run(animDuration);
    }
    #endregion

    #region EDITOR HELPERS
    [Button("CAPTURE TARGET")]
    public void CaptureTargetsEditor(){
        if(block == null) block = GetComponent<UIBlock2D>();
        CaptureTargets();
    }

    [Button("CAPTURE ORIGINAL")]
    public void CaptureOriginalsEditor(){
        if(block == null) block = GetComponent<UIBlock2D>();
        CaptureOriginals();
    }

    [Button("SNAP TO TARGET")]
    public void SnapToTargetEditor() => SnapToTarget();

    [Button("SNAP TO ORIGINAL")]
    public void SnapToOriginalEditor() => SnapToOriginal();
    #endregion
}