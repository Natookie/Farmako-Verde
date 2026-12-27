using UnityEngine;
using NaughtyAttributes;
using Nova;

public class PanelItem : MonoBehaviour, IPanelAnimatable
{
    [Header("REFERENCES")]
    [SerializeField] private UIBlock2D block;

    [Header("ANIM")]
    [SerializeField] private bool sameDuration = true;
    [SerializeField, ShowIf(nameof(sameDuration))] private float animDuration = 0.3f;
    [SerializeField, HideIf(nameof(sameDuration))] private Vector2 animDurationRange = new Vector2(0.3f, 0.3f);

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
    public float   AnimDuration     => sameDuration ? animDuration : animDurationRange.x;
    public float   ExitDuration     => sameDuration ? animDuration : animDurationRange.y;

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

        Vector2 currentPos = block.Position.XY.Value;
        if((currentPos - targetPosition).sqrMagnitude > 0.0001f){
            moveHandle = new MoveAnimation{
                Block = block,
                From = currentPos,
                To = targetPosition
            }.Run(AnimDuration);
        }

        scaleHandle = new LocalScaleAnimation{
            Target = block.transform,
            From = block.transform.localScale,
            To = targetScale
        }.Run(AnimDuration);
    }

    public void AnimateToOriginal(){
        if(block == null) return;

        moveHandle.Cancel();
        scaleHandle.Cancel();

        moveHandle = new MoveAnimation{
            Block = block,
            From = block.Position.XY.Value,
            To = originalPosition
        }.Run(ExitDuration);

        scaleHandle = new LocalScaleAnimation{
            Target = block.transform,
            From = block.transform.localScale,
            To = originalScale
        }.Run(ExitDuration);
    }

    public bool IsAtOriginal(){
        if(block == null) return true;

        Vector2 pos = block.Position.XY.Value;
        Vector3 scale = block.transform.localScale;

        bool posAtOriginal = Mathf.Abs(pos.x - originalPosition.x) < 0.001f && Mathf.Abs(pos.y - originalPosition.y) < 0.001f;
        bool scaleAtOriginal = Mathf.Abs(scale.x - originalScale.x) < 0.001f
            && Mathf.Abs(scale.y - originalScale.y) < 0.001f
            && Mathf.Abs(scale.z - originalScale.z) < 0.001f;

        return posAtOriginal && scaleAtOriginal;
    }

    public bool IsAtTarget(){
        if(block == null) return true;

        Vector2 pos = block.Position.XY.Value;
        Vector3 scale = block.transform.localScale;

        bool posAtTarget = Mathf.Abs(pos.x - targetPosition.x) < 0.001f && Mathf.Abs(pos.y - targetPosition.y) < 0.001f;
        bool scaleAtTarget = Mathf.Abs(scale.x - targetScale.x) < 0.001f
            && Mathf.Abs(scale.y - targetScale.y) < 0.001f
            && Mathf.Abs(scale.z - targetScale.z) < 0.001f;

        return posAtTarget && scaleAtTarget;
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
        }.Run(AnimDuration);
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

    public void CancelAnimations(bool snapToTarget){
        moveHandle.Cancel();
        scaleHandle.Cancel();

        if(snapToTarget) SnapToTarget();
        else SnapToOriginal();
    }
}