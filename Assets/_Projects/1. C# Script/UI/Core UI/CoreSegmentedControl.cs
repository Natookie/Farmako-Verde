using UnityEngine;
using UnityEngine.Events;
using NaughtyAttributes;
using System.Collections;

[System.Serializable]
public class SegmentedValueChangedEvent : UnityEvent<int> { }

public class CoreSegmentedControl : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private CoreButton[] buttons;
    [SerializeField] private Nova.UIBlock2D selector;

    [Header("VALUE")]
    [SerializeField] private int defaultIndex = 0;
    [SerializeField] private bool notifyOnStart = false;

    [Header("ANIMATION")]
    [SerializeField] private float slideDuration = 0.15f;

    [Header("EVENT")]
    [SerializeField] private SegmentedValueChangedEvent onValueChanged = new SegmentedValueChangedEvent();
    public SegmentedValueChangedEvent OnValueChanged => onValueChanged;

    [Header("QUICK DEBUG")]
    [ReadOnly] public int selectedIndex;

    private UnityAction[] clickHandlers;
    private Coroutine slideRoutine;

    public int Count => buttons != null ? buttons.Length : 0;

    void Awake(){
        WireButtons();
        ApplySelection(defaultIndex, animate: false);
    }

    void Start(){
        if(notifyOnStart && onValueChanged != null) onValueChanged.Invoke(selectedIndex);
    }

    void WireButtons(){
        if(buttons == null) return;
        clickHandlers = new UnityAction[buttons.Length];

        for(int i = 0; i < buttons.Length; i++){
            if(buttons[i] == null) continue;
            int captured = i;
            clickHandlers[i] = () => OnButtonClicked(captured);
            buttons[i].OnClick.AddListener(clickHandlers[i]);
        }
    }

    void OnDestroy(){
        if(buttons == null || clickHandlers == null) return;

        for(int i = 0; i < buttons.Length; i++){
            if(buttons[i] == null || clickHandlers[i] == null) continue;
            buttons[i].OnClick.RemoveListener(clickHandlers[i]);
        }
    }

    void OnButtonClicked(int index){
        if(index == selectedIndex) return;

        ApplySelection(index, animate: true);
        onValueChanged.Invoke(selectedIndex);
    }

    public void SetIndex(int index, bool notify = true){
        int clamped = Mathf.Clamp(index, 0, Mathf.Max(0, Count - 1));
        if(clamped == selectedIndex && !notify) return;

        ApplySelection(clamped, animate: false);

        if(notify) onValueChanged.Invoke(selectedIndex);
    }

    void ApplySelection(int index, bool animate){
        if(Count == 0) return;

        selectedIndex = Mathf.Clamp(index, 0, Count - 1);

        for(int i = 0; i < Count; i++){
            if(buttons[i] == null) continue;
            buttons[i].SetSelected(i == selectedIndex);
        }

        if(selector == null) return;

        float targetPercent = (float)selectedIndex / Count;

        if(!animate || slideDuration <= 0f || !isActiveAndEnabled){
            if(slideRoutine != null){
                StopCoroutine(slideRoutine);
                slideRoutine = null;
            }
            selector.Position.X.Percent = targetPercent;
            return;
        }

        if(slideRoutine != null) StopCoroutine(slideRoutine);
        slideRoutine = StartCoroutine(SlideSelector(targetPercent));
    }

    IEnumerator SlideSelector(float targetPercent){
        float startPercent = selector.Position.X.Percent;
        float t = 0f;

        while(t < slideDuration){
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / slideDuration);
            selector.Position.X.Percent = Mathf.Lerp(startPercent, targetPercent, k);
            yield return null;
        }

        selector.Position.X.Percent = targetPercent;
        slideRoutine = null;
    }
}