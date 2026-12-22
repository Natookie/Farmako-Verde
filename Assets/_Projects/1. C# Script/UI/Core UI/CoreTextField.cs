using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using Nova;
using NaughtyAttributes;
using System;
using System.Collections;

[System.Serializable]
public class TextFieldChangedEvent : UnityEvent<string> { }

[RequireComponent(typeof(Nova.Interactable))]
public class CoreTextField : MonoBehaviour
{
    public enum InputFilter { All, AlphabetOnly, NumbersOnly }

    public static int FocusedCount { get; private set; }
    public static bool IsAnyFocused => FocusedCount > 0;

    [Header("REFERENCES")]
    [SerializeField] private UIBlock2D containerBlock;
    [SerializeField] private UIBlock2D inputFieldWrapper;
    [SerializeField] private TextBlock inputField;
    [SerializeField] private UIBlock2D horizontalLine;
    [SerializeField] private TextBlock placeholder;
    [SerializeField] private ClipMask clipMask;
    [SerializeField] private Scroller scroller;

    [Header("INPUT")]
    [SerializeField] private InputFilter filter = InputFilter.All;
    [SerializeField] private string placeholderText = "Enter text...";
    [SerializeField] private int characterLimit = 0;

    [Header("CURSOR")]
    [SerializeField] private bool showCursor = true;
    [SerializeField] private float cursorBlinkInterval = 0.5f;
    [SerializeField] private Color32 cursorColor = new Color32(255, 255, 255, 255);

    [Header("FOCUS VISUAL")]
    [SerializeField] private Color32 unfocusedTextColor = new Color32(160, 160, 160, 255);
    [SerializeField] private Color32 focusedTextColor   = new Color32(255, 255, 255, 255);
    [SerializeField] private float focusColorDuration   = 0.1f;

    [Header("BACKSPACE")]
    [SerializeField] private float backspaceInitialDelay = 0.5f;
    [SerializeField] private float backspaceRepeatRate = 0.1f;

    [Header("EVENT")]
    [SerializeField] private TextFieldChangedEvent onValueChanged = new TextFieldChangedEvent();
    [SerializeField] private UnityEvent onFocus = new UnityEvent();
    [SerializeField] private UnityEvent onBlur = new UnityEvent();
    [SerializeField] private UnityEvent onSubmit = new UnityEvent();

    public TextFieldChangedEvent OnValueChanged => onValueChanged;
    public UnityEvent OnFocus => onFocus;
    public UnityEvent OnBlur => onBlur;
    public UnityEvent OnSubmit => onSubmit;

    public event Action<string> OnTextChanged;
    public event Action OnFocused;
    public event Action OnBlurred;

    [Header("QUICK DEBUG")]
    [ReadOnly] public string currentText = "";
    [ReadOnly] public bool isFocused = false;

    private Nova.Interactable interactable;
    private Coroutine cursorRoutine;
    private Coroutine focusColorRoutine;
    private float nextBackspaceTime;
    private bool backspaceHeld;
    private bool cursorVisible = true;
    private Vector3 cursorBaseScale = Vector3.one;
    private string lastScrolledText = "";

    public string Text{
        get => currentText;
        set => SetText(value, notify: false);
    }

    public bool IsFocused => isFocused;

    void Awake(){
        interactable = GetComponent<Nova.Interactable>();

        if(containerBlock == null) containerBlock = GetComponent<UIBlock2D>();
        if(clipMask == null && inputFieldWrapper != null) clipMask = inputFieldWrapper.GetComponent<ClipMask>();
        if(scroller == null && inputFieldWrapper != null) scroller = inputFieldWrapper.GetComponent<Scroller>();
        if(!ValidateReferences()) return;

        if(horizontalLine != null){
            horizontalLine.Color = cursorColor;
            cursorBaseScale = horizontalLine.transform.localScale;
            if(cursorBaseScale == Vector3.zero) cursorBaseScale = Vector3.one;
        }

        SetPlaceholder(placeholderText);
        SetText(currentText, notify: false);
        ApplyTextColor(unfocusedTextColor, 0f);
        SetCursorVisible(false);
    }

    bool ValidateReferences(){
        if(containerBlock == null){
            Debug.LogError($"{name}: containerBlock is missing.", this);
            enabled = false;
            return false;
        }
        if(inputField == null){
            Debug.LogError($"{name}: inputField is missing.", this);
            enabled = false;
            return false;
        }
        return true;
    }

    void OnEnable(){
        if(Keyboard.current != null) Keyboard.current.onTextInput += HandleTextInput;
        ApplyTextColor(isFocused ? focusedTextColor : unfocusedTextColor, 0f);
        RefreshDisplay();
    }

    void OnDisable(){
        if(Keyboard.current != null) Keyboard.current.onTextInput -= HandleTextInput;

        if(cursorRoutine != null){
            StopCoroutine(cursorRoutine);
            cursorRoutine = null;
        }

        if(focusColorRoutine != null){
            StopCoroutine(focusColorRoutine);
            focusColorRoutine = null;
        }

        if(isFocused && FocusedCount > 0) FocusedCount--;

        backspaceHeld = false;
        isFocused = false;

        SetCursorVisible(false);
        ApplyTextColor(unfocusedTextColor, 0f);
        RefreshDisplay();
    }

    void Update(){
        HandlePointerFocus();

        if(!isFocused) return;

        HandleBackspace();
        HandleSpecialKeys();
    }

    void HandlePointerFocus(){
        if(Mouse.current == null) return;
        if(!Mouse.current.leftButton.wasPressedThisFrame) return;

        bool overField = PointerState.IsPointerOverBlock(containerBlock);

        if(overField){
            if(!isFocused) Focus();
        }
        else if(isFocused){
            Blur();
        }
    }

    void Focus(){
        if(isFocused) return;
        isFocused = true;
        FocusedCount++;

        if(placeholder != null) placeholder.gameObject.SetActive(false);
        if(horizontalLine != null){
            cursorVisible = true;
            SetCursorVisible(showCursor);
            StartCursorBlink();
        }

        ApplyTextColor(focusedTextColor, focusColorDuration);

        OnFocused?.Invoke();
        onFocus?.Invoke();
    }

    public void Blur(){
        if(!isFocused) return;
        isFocused = false;
        if(FocusedCount > 0) FocusedCount--;

        StopCursorBlink();
        ApplyTextColor(unfocusedTextColor, focusColorDuration);
        RefreshDisplay();

        OnBlurred?.Invoke();
        onBlur?.Invoke();
    }

    void HandleTextInput(char c){
        if(!isFocused) return;
        if(c == '\b') return;
        if(c == '\n' || c == '\r'){
            onSubmit?.Invoke();
            return;
        }

        if(!IsCharacterAllowed(c)) return;
        if(characterLimit > 0 && currentText.Length >= characterLimit) return;

        currentText += c;
        RefreshDisplay();
        NotifyChanged();
    }

    bool IsCharacterAllowed(char c){
        if(filter == InputFilter.AlphabetOnly) return char.IsLetter(c);
        if(filter == InputFilter.NumbersOnly)  return char.IsDigit(c);
        return !char.IsControl(c);
    }

    void HandleBackspace(){
        Keyboard kb = Keyboard.current;
        if(kb == null) return;

        if(kb.backspaceKey.wasPressedThisFrame){
            DeleteLastCharacter();
            backspaceHeld = true;
            nextBackspaceTime = Time.unscaledTime + backspaceInitialDelay;
        }
        else if(kb.backspaceKey.isPressed && backspaceHeld){
            if(Time.unscaledTime >= nextBackspaceTime){
                DeleteLastCharacter();
                nextBackspaceTime = Time.unscaledTime + backspaceRepeatRate;
            }
        }
        else if(kb.backspaceKey.wasReleasedThisFrame){
            backspaceHeld = false;
        }
    }

    void DeleteLastCharacter(){
        if(currentText.Length == 0) return;
        currentText = currentText.Substring(0, currentText.Length - 1);
        RefreshDisplay();
        NotifyChanged();
    }

    void HandleSpecialKeys(){
        Keyboard kb = Keyboard.current;
        if(kb == null) return;

        if(kb.escapeKey.wasPressedThisFrame){
            Blur();
            return;
        }

        bool ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;

        if(ctrl && kb.cKey.wasPressedThisFrame && !string.IsNullOrEmpty(currentText))
            GUIUtility.systemCopyBuffer = currentText;

        if(ctrl && kb.vKey.wasPressedThisFrame){
            string clip = GUIUtility.systemCopyBuffer;
            if(string.IsNullOrEmpty(clip)) return;

            bool changed = false;
            foreach(char c in clip){
                if(!IsCharacterAllowed(c)) continue;
                if(characterLimit > 0 && currentText.Length >= characterLimit) continue;
                currentText += c;
                changed = true;
            }

            if(changed){
                RefreshDisplay();
                NotifyChanged();
            }
        }

        if(ctrl && kb.xKey.wasPressedThisFrame && !string.IsNullOrEmpty(currentText)){
            GUIUtility.systemCopyBuffer = currentText;
            currentText = "";
            RefreshDisplay();
            NotifyChanged();
        }
    }

    void RefreshDisplay(){
        if(inputField != null) inputField.Text = currentText;

        if(placeholder != null){
            bool show = string.IsNullOrEmpty(currentText) && !isFocused;
            placeholder.gameObject.SetActive(show);
            if(show) placeholder.Color = unfocusedTextColor;
        }

        EnsureCaretVisible();
    }

    void EnsureCaretVisible(){
        if(scroller == null || inputFieldWrapper == null) return;
        if(currentText == lastScrolledText) return;
        lastScrolledText = currentText;

        inputFieldWrapper.CalculateLayout();
        if(inputField != null) inputField.CalculateLayout();

        scroller.ScrollToIndex(1);
    }

    void ApplyTextColor(Color32 target, float duration){
        if(inputField == null) return;

        if(focusColorRoutine != null){
            StopCoroutine(focusColorRoutine);
            focusColorRoutine = null;
        }

        if(duration <= 0f || !isActiveAndEnabled){
            inputField.Color = target;
            return;
        }

        focusColorRoutine = StartCoroutine(FocusColorRoutine(target, duration));
    }

    IEnumerator FocusColorRoutine(Color32 target, float duration){
        Color32 start = inputField.Color;
        float t = 0f;

        while(t < duration){
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duration);
            inputField.Color = Color32.Lerp(start, target, k);
            yield return null;
        }

        inputField.Color = target;
        focusColorRoutine = null;
    }

    void SetCursorVisible(bool visible){
        if(horizontalLine == null) return;
        horizontalLine.transform.localScale = visible
            ? cursorBaseScale
            : new Vector3(0f, cursorBaseScale.y, cursorBaseScale.z);
    }

    void StartCursorBlink(){
        StopCursorBlink();
        if(!showCursor) return;
        cursorRoutine = StartCoroutine(CursorBlinkRoutine());
    }

    void StopCursorBlink(){
        if(cursorRoutine != null){
            StopCoroutine(cursorRoutine);
            cursorRoutine = null;
        }

        cursorVisible = true;
        SetCursorVisible(false);
    }

    IEnumerator CursorBlinkRoutine(){
        while(isFocused){
            cursorVisible = !cursorVisible;
            SetCursorVisible(cursorVisible && showCursor);

            yield return new WaitForSecondsRealtime(cursorBlinkInterval);
        }

        cursorRoutine = null;
    }

    void NotifyChanged(){
        OnTextChanged?.Invoke(currentText);
        onValueChanged?.Invoke(currentText);
    }

    #region SETTER GETTER
    public void SetText(string value, bool notify = true){
        currentText = value ?? string.Empty;
        RefreshDisplay();

        if(notify) NotifyChanged();
    }

    public string GetText() => currentText;

    public void SetFilter(InputFilter newFilter){
        filter = newFilter;
    }

    public InputFilter GetFilter() => filter;

    public void SetPlaceholder(string text){
        placeholderText = text ?? string.Empty;
        if(placeholder != null) placeholder.Text = placeholderText;
        RefreshDisplay();
    }

    public void SetInteractable(bool enable){
        if(interactable != null) interactable.enabled = enable;
        if(!enable) Blur();
    }
    #endregion
}