using UnityEngine;
using UnityEngine.Events;
using Nova;
using System;
using System.Collections;

[RequireComponent(typeof(Nova.Interactable))]
public class CoreButton : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private UIBlock2D containerBlock;
    [SerializeField] private UIBlock2D baseBlock;
    [SerializeField] private UIBlock2D baseIconBlock;
    [SerializeField] private TextBlock baseTextBlock;
    [SerializeField] private UIBlockAnimator animator;
    [SerializeField] private ClipMask clipMask;

    [SerializeField] private bool animate = true;
    [SerializeField] private bool syncIconWithText = true;

    [SerializeField] private bool useToggleSprite = false;
    [SerializeField] private Sprite toggleNormalSprite;
    [SerializeField] private Sprite toggleSelectedSprite;

    [SerializeField] private bool useHoverSprite = false;
    [SerializeField] private Sprite hoverSprite;
    [SerializeField] private Sprite unhoverSprite;

    [SerializeField] private bool playClickSfx = true;
    [SerializeField] private bool playHoverSfx = true;
    [SerializeField] private string clickSfxId = "Button_Click";
    [SerializeField] private string hoverSfxId = "Button_Hover";

    [SerializeField] private UnityEvent onClick   = new UnityEvent();
    [SerializeField] private UnityEvent onRightClick = new UnityEvent();
    [SerializeField] private UnityEvent onHover   = new UnityEvent();
    [SerializeField] private UnityEvent onUnhover = new UnityEvent();

    public UnityEvent OnClick   => onClick;
    public UnityEvent OnRightClick => onRightClick;
    public UnityEvent OnHover   => onHover;
    public UnityEvent OnUnhover => onUnhover;

    public event Action OnClicked;
    public event Action OnRightClicked;
    public event Action<bool> OnSelectedChanged;

    [System.Serializable]
    public struct ColorSet
    {
        public Color32 unhover;
        public Color32 hover;
        public Color32 clicked;

        public static ColorSet OpaqueWhite(){
            return new ColorSet{
                unhover = new Color32(255, 255, 255, 255),
                hover   = new Color32(255, 255, 255, 255),
                clicked = new Color32(255, 255, 255, 255)
            };
        }
    }

    [System.Serializable]
    public struct ShakeSet { public float amplitude; public float frequency; public float duration; }

    [SerializeField] private bool showColor = true;
    [SerializeField] private ColorSet baseColors = new ColorSet{ unhover = new Color32(255,255,255,255), hover = new Color32(255,255,255,255), clicked = new Color32(255,255,255,255) };
    [SerializeField] private ColorSet textColors = new ColorSet{ unhover = new Color32(255,255,255,255), hover = new Color32(255,255,255,255), clicked = new Color32(255,255,255,255) };
    [SerializeField] private ColorSet iconColors = new ColorSet{ unhover = new Color32(255,255,255,255), hover = new Color32(255,255,255,255), clicked = new Color32(255,255,255,255) };

    [Header("SELECTED COLORS")]
    [SerializeField] private ColorSet selectedColors = new ColorSet{ unhover = new Color32(255,255,255,255), hover = new Color32(255,255,255,255), clicked = new Color32(255,255,255,255) };
    [SerializeField] private ColorSet selectedTextColors = new ColorSet{ unhover = new Color32(255,255,255,255), hover = new Color32(255,255,255,255), clicked = new Color32(255,255,255,255) };
    [SerializeField] private ColorSet selectedIconColors = new ColorSet{ unhover = new Color32(255,255,255,255), hover = new Color32(255,255,255,255), clicked = new Color32(255,255,255,255) };

    [SerializeField] private Color32 disabledTint = new Color32(150, 150, 150, 255);
    [SerializeField] private float disabledTintDuration = 0.1f;

    [SerializeField] private float colorDuration = 0.1f;
    [SerializeField] private float hoverDuration = 0.15f;
    [SerializeField] private float clickDuration = 0.1f;

    [SerializeField] private bool scaleOnHover = false;
    [SerializeField] private bool moveOnHover = false;
    [SerializeField] private bool shakeOnHover = false;

    [SerializeField] private Vector2 hoverScaleTo = Vector2.one;
    [SerializeField] private Vector2 hoverMoveTo = Vector2.zero;
    [SerializeField] private ShakeSet hoverShake;

    [SerializeField] private bool scaleOnClick = false;
    [SerializeField] private bool moveOnClick = false;
    [SerializeField] private bool shakeOnClick = false;

    [SerializeField] private Vector2 clickScaleTo = Vector2.one;
    [SerializeField] private Vector2 clickMoveTo = Vector2.zero;
    [SerializeField] private ShakeSet clickShake;

    [Header("ICON")]
    [SerializeField] private Sprite defaultIcon;

    bool ShowBlockColor => animate && showColor && baseBlock != null;
    bool ShowTextColor  => animate && showColor && baseTextBlock != null;
    bool ShowIconColor  => animate && showColor && baseIconBlock != null;

    bool HasText => baseTextBlock != null;
    bool HasIcon => baseIconBlock != null;

    ColorSet EffectiveIconColors         => HasText ? (syncIconWithText ? textColors : iconColors) : iconColors;
    ColorSet EffectiveSelectedIconColors => HasText ? (syncIconWithText ? selectedTextColors : selectedIconColors) : selectedIconColors;

    private static readonly Color OriginalTint = Color.white;
    private static readonly Vector3 SafeScale = Vector3.one;

    private bool _isSelected;
    private bool _isHovered;
    private bool _isInteractable = true;
    private bool _toggleSelected;
    private Sprite _defaultIcon;
    private Coroutine _tintRoutine;
    private Coroutine _settleRoutine;

    public bool IsSelected => _isSelected;
    public bool IsHovered  => _isHovered;
    public bool IsInteractable => _isInteractable;
    public bool ToggleSelected => _toggleSelected;

    private Nova.Interactable interactable;

    ColorSet CurrentBlockColors => _isSelected ? selectedColors : baseColors;
    ColorSet CurrentTextColors  => _isSelected ? selectedTextColors : textColors;
    ColorSet CurrentIconColors  => _isSelected ? EffectiveSelectedIconColors : EffectiveIconColors;

    public string Text{
        get => baseTextBlock != null ? baseTextBlock.Text : string.Empty;
        set => SetText(value);
    }

    public Sprite Icon{
        get => _defaultIcon;
        set => SetIcon(value);
    }

    void Reset(){
        baseColors = ColorSet.OpaqueWhite();
        textColors = ColorSet.OpaqueWhite();
        iconColors = ColorSet.OpaqueWhite();
        selectedColors = ColorSet.OpaqueWhite();
        selectedTextColors = ColorSet.OpaqueWhite();
        selectedIconColors = ColorSet.OpaqueWhite();
    }

    void Awake(){
        if(clipMask == null) clipMask = GetComponent<ClipMask>();
        if(animator == null) animator = GetComponent<UIBlockAnimator>();
        if(animator == null) animate = false;

        if(!ValidateReferences()) return;

        _defaultIcon = defaultIcon != null
            ? defaultIcon
            : (baseIconBlock != null ? baseIconBlock.Sprite : null);

        if(clipMask != null) clipMask.Tint = OriginalTint;

        if(animate){
            animator.CaptureOriginals();

            if(animator.OriginalScale == Vector3.zero){
                if(containerBlock != null) containerBlock.transform.localScale = SafeScale;
                animator.SetOriginalScale(SafeScale);
            }

            if(ShowBlockColor) animator.AnimateBlockColor(CurrentBlockColors.unhover, 0f);
            if(ShowTextColor)  animator.AnimateTextColor(CurrentTextColors.unhover, 0f);
            if(ShowIconColor)  animator.AnimateIconColor(CurrentIconColors.unhover, 0f);
        }

        RefreshIcon();

        if(containerBlock != null){
            containerBlock.AddGestureHandler<Gesture.OnClick>(OnButtonClick);
            containerBlock.AddGestureHandler<Gesture.OnHover>(OnButtonHover);
            containerBlock.AddGestureHandler<Gesture.OnUnhover>(OnButtonUnhover);
        }

        interactable = GetComponent<Nova.Interactable>();
    }

    bool ValidateReferences(){
        if(containerBlock == null){
            Debug.LogError($"{name}: containerBlock is missing.", this);
            enabled = false;
            return false;
        }

        if(animate && animator == null){
            Debug.LogError($"{name}: animate is enabled but no UIBlockAnimator is assigned.", this);
            enabled = false;
            return false;
        }

        return true;
    }

    void OnEnable(){
        if(clipMask != null)
            clipMask.Tint = _isInteractable ? OriginalTint : (Color)disabledTint;

        SnapToBase();
    }

    void OnButtonClick(Gesture.OnClick evt){
        if(!_isInteractable) return;

        if(playClickSfx && AudioManager.Instance != null) AudioManager.Instance.PlaySFX(clickSfxId);
        if(animate){
            var blockColors = CurrentBlockColors;
            var textCols    = CurrentTextColors;
            var iconCols    = CurrentIconColors;

            if(ShowBlockColor) animator.AnimateBlockColor(blockColors.clicked, colorDuration);
            if(ShowTextColor)  animator.AnimateTextColor(textCols.clicked, colorDuration);
            if(ShowIconColor)  animator.AnimateIconColor(iconCols.clicked, colorDuration);

            if(scaleOnClick) animator.AnimateScale(Vector2.one, clickScaleTo, clickDuration, true);
            if(moveOnClick)  animator.AnimateMove(Vector2.zero, clickMoveTo, clickDuration, true);
            if(shakeOnClick) animator.AnimateShake(clickShake.amplitude, clickShake.frequency, clickShake.duration);

            float settleDelay = colorDuration;
            if(clickDuration > settleDelay) settleDelay = clickDuration;
            if(shakeOnClick && clickShake.duration > settleDelay) settleDelay = clickShake.duration;

            if(_settleRoutine != null) StopCoroutine(_settleRoutine);
            _settleRoutine = StartCoroutine(SettleAfterClick(settleDelay));
        }

        MouseState mouseState = evt.Interaction.UserData as MouseState;
        bool isRightClick = mouseState != null && mouseState.RightPressed;
        if(isRightClick){
            OnRightClicked?.Invoke();
            onRightClick?.Invoke();
            return;
        }

        OnClicked?.Invoke();
        onClick?.Invoke();
    }

    IEnumerator SettleAfterClick(float delay){
        yield return new WaitForSecondsRealtime(delay);
        _settleRoutine = null;

        if(this == null) yield break;

        if(!isActiveAndEnabled){
            SnapToBase();
            yield break;
        }

        if(_isHovered) ApplyHoverVisual();
        else           ApplyUnhoverVisual();
    }

    void OnButtonHover(Gesture.OnHover evt){
        if(!_isInteractable) return;
        _isHovered = true;

        if(playHoverSfx && AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(hoverSfxId);

        ApplyHoverVisual();
        onHover?.Invoke();
    }

    void OnButtonUnhover(Gesture.OnUnhover evt){
        _isHovered = false;
        ApplyUnhoverVisual();
        onUnhover?.Invoke();
    }

    Sprite ResolveCurrentIcon(){
        if(useToggleSprite){
            if(_toggleSelected && toggleSelectedSprite != null) return toggleSelectedSprite;
            if(useHoverSprite && _isHovered && hoverSprite != null) return hoverSprite;
            if(toggleNormalSprite != null) return toggleNormalSprite;
            return _defaultIcon;
        }

        if(useHoverSprite){
            if(_isHovered && hoverSprite != null) return hoverSprite;
            if(unhoverSprite != null) return unhoverSprite;
            return _defaultIcon;
        }

        return _defaultIcon;
    }

    void RefreshIcon(){
        if(baseIconBlock == null) return;
        Sprite target = ResolveCurrentIcon();
        if(target != null) baseIconBlock.SetImage(target);
    }

    void ApplyHoverVisual(){
        if(!animate) return;

        RefreshIcon();

        var blockColors = CurrentBlockColors;
        var textCols    = CurrentTextColors;
        var iconCols    = CurrentIconColors;

        if(ShowBlockColor) animator.AnimateBlockColor(blockColors.hover, colorDuration);
        if(ShowTextColor)  animator.AnimateTextColor(textCols.hover, colorDuration);
        if(ShowIconColor)  animator.AnimateIconColor(iconCols.hover, colorDuration);

        if(scaleOnHover) animator.AnimateScale(Vector2.one, hoverScaleTo, hoverDuration, true);
        else if(scaleOnClick) animator.AnimateScale(Vector2.one, Vector2.one, hoverDuration, true);

        if(moveOnHover) animator.AnimateMove(Vector2.zero, hoverMoveTo, hoverDuration, true);
        else if(moveOnClick) animator.AnimateMove(Vector2.zero, Vector2.zero, hoverDuration, true);

        if(shakeOnHover) animator.AnimateShake(hoverShake.amplitude, hoverShake.frequency, hoverShake.duration);
    }

    void ApplyUnhoverVisual(){
        if(!animate) return;

        RefreshIcon();

        var blockColors = CurrentBlockColors;
        var textCols    = CurrentTextColors;
        var iconCols    = CurrentIconColors;

        if(ShowBlockColor) animator.AnimateBlockColor(blockColors.unhover, colorDuration);
        if(ShowTextColor)  animator.AnimateTextColor(textCols.unhover, colorDuration);
        if(ShowIconColor)  animator.AnimateIconColor(iconCols.unhover, colorDuration);

        if(scaleOnHover || scaleOnClick) animator.AnimateScale(Vector2.one, Vector2.one, hoverDuration, true);
        if(moveOnHover  || moveOnClick)  animator.AnimateMove(Vector2.zero, Vector2.zero, hoverDuration, true);
    }

    void ApplyTint(Color target, float duration){
        if(clipMask == null) return;

        if(_tintRoutine != null){
            StopCoroutine(_tintRoutine);
            _tintRoutine = null;
        }

        if(duration <= 0f || !isActiveAndEnabled){
            clipMask.Tint = target;
            return;
        }

        _tintRoutine = StartCoroutine(TintRoutine(target, duration));
    }

    IEnumerator TintRoutine(Color target, float duration){
        Color start = clipMask.Tint;
        float t = 0f;

        while(t < duration){
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            clipMask.Tint = Color.Lerp(start, target, k);
            yield return null;
        }

        clipMask.Tint = target;
        _tintRoutine = null;
    }

    void SnapToBase(){
        if(animator != null){
            if(containerBlock != null){
                Vector3 target = animator.OriginalScale;
                if(target == Vector3.zero) target = SafeScale;
                containerBlock.transform.localScale = target;
            }

            if(baseBlock != null){
                baseBlock.Position.X.Value = animator.OriginalPosition.x;
                baseBlock.Position.Y.Value = animator.OriginalPosition.y;
            }
        }

        if(!showColor) return;

        if(baseBlock != null)     baseBlock.Color = _isSelected ? selectedColors.unhover : baseColors.unhover;
        if(baseTextBlock != null) baseTextBlock.Color = _isSelected ? selectedTextColors.unhover : textColors.unhover;
        if(baseIconBlock != null) baseIconBlock.Color = _isSelected ? EffectiveSelectedIconColors.unhover : EffectiveIconColors.unhover;
    }

    public void SetSelected(bool selected){
        if(_isSelected == selected) return;
        _isSelected = selected;

        if(!animate) return;
        if(!isActiveAndEnabled) return;

        if(_isHovered) ApplyHoverVisual();
        else           ApplyUnhoverVisual();
    }

    public void SetToggleSelected(bool selected, bool silent = false){
        if(this == null) return;
        if(_toggleSelected == selected) return;
        _toggleSelected = selected;
        RefreshIcon();
        if(!silent) OnSelectedChanged?.Invoke(_toggleSelected);
    }

    public void SetToggleSprites(Sprite normal, Sprite selected){
        toggleNormalSprite   = normal;
        toggleSelectedSprite = selected;
        RefreshIcon();
    }

    public void SetHoverSprites(Sprite hover, Sprite unhover){
        hoverSprite   = hover;
        unhoverSprite = unhover;
        RefreshIcon();
    }

    void OnDisable(){
        _isHovered = false;

        if(_settleRoutine != null){
            StopCoroutine(_settleRoutine);
            _settleRoutine = null;
        }

        if(_tintRoutine != null){
            StopCoroutine(_tintRoutine);
            _tintRoutine = null;
        }

        if(clipMask != null)
            clipMask.Tint = _isInteractable ? OriginalTint : (Color)disabledTint;

        SnapToBase();
        RefreshIcon();
        ApplyUnhoverVisual();
    }

    #region SETTER GETTER
    public void SetText(string text){
        if(baseTextBlock == null) return;
        baseTextBlock.Text = text;
    }
    public string GetText() => baseTextBlock != null ? baseTextBlock.Text : string.Empty;

    public void SetIcon(Sprite sprite){
        if(baseIconBlock == null) return;
        defaultIcon = sprite;
        _defaultIcon = sprite;
        RefreshIcon();
    }
    public Sprite GetIcon() => _defaultIcon;

    public void SetInteractable(bool enable){
        if(_isInteractable == enable) return;
        _isInteractable = enable;

        if(interactable != null) interactable.enabled = enable;

        if(!enable) _isHovered = false;

        if(clipMask != null){
            Color target = enable ? OriginalTint : (Color)disabledTint;

            if(!isActiveAndEnabled){
                if(_tintRoutine != null){
                    StopCoroutine(_tintRoutine);
                    _tintRoutine = null;
                }
                clipMask.Tint = target;
            }
            else{
                ApplyTint(target, disabledTintDuration);
            }
        }

        if(!isActiveAndEnabled) return;

        if(_isHovered) ApplyHoverVisual();
        else           ApplyUnhoverVisual();
    }

    public void SetIconBlock(UIBlock2D block){
        baseIconBlock = block;
        _defaultIcon = defaultIcon != null ? defaultIcon : (block != null ? block.Sprite : null);
    }
    #endregion

    #region EDITOR HELPERS
    public void ResetColorsToOpaque(){
        baseColors = ColorSet.OpaqueWhite();
        textColors = ColorSet.OpaqueWhite();
        iconColors = ColorSet.OpaqueWhite();
        selectedColors = ColorSet.OpaqueWhite();
        selectedTextColors = ColorSet.OpaqueWhite();
        selectedIconColors = ColorSet.OpaqueWhite();
    }

#if UNITY_EDITOR
    public void Init(){
        containerBlock = GetComponent<UIBlock2D>();
        if(containerBlock) baseBlock = containerBlock.GetChild(0).GetComponent<UIBlock2D>();
        if(baseBlock) baseTextBlock = baseBlock.GetChild(1).GetComponent<TextBlock>();
        if(baseBlock) baseIconBlock = baseBlock.GetChild(0).GetComponent<UIBlock2D>();

        if(animator == null) animator = GetComponent<UIBlockAnimator>();
        if(clipMask == null) clipMask = GetComponent<ClipMask>();
    }
#endif

    public void AddAnimator(){
        if(animator == null) animator = gameObject.AddComponent<UIBlockAnimator>();
        animator.Assign(containerBlock, baseBlock, baseTextBlock, baseIconBlock);
    }

    public UIBlock2D ContainerBlock => containerBlock;
    public UIBlock2D BaseBlock => baseBlock;
    public UIBlock2D BaseIconBlock => baseIconBlock;
    public TextBlock BaseTextBlock => baseTextBlock;
    public UIBlockAnimator Animator => animator;
    public ClipMask ClipMask => clipMask;
    #endregion
}