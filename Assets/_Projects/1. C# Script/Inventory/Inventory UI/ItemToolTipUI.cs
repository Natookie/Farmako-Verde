using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Nova;
using TMPro;

public class ItemTooltipUI : MonoBehaviour
{
    public static ItemTooltipUI Instance { get; private set; }

    [SerializeField] private Canvas parentCanvas;
    [SerializeField] private RectTransform rect;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Vector2 offset = new Vector2(16f, -16f);

    private bool isVisible;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        if(rect == null) rect = GetComponent<RectTransform>();
        Hide();
    }

    void Update(){
        if(!isVisible || rect == null) return;
        if(Mouse.current == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rect.parent as RectTransform,
            Mouse.current.position.ReadValue(),
            parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? parentCanvas.worldCamera : null,
            out Vector2 localPoint
        );

        rect.anchoredPosition = localPoint + offset;
    }

    public void Show(string itemName){
        if(string.IsNullOrEmpty(itemName)) return;

        if(nameText != null){
            nameText.text = itemName;
            nameText.raycastTarget = false;
        }

        if(!gameObject.activeSelf) gameObject.SetActive(true);
        isVisible = true;

        if(rect != null) rect.SetAsLastSibling();
    }

    public void Hide(){
        isVisible = false;
        if(gameObject.activeSelf) gameObject.SetActive(false);
    }

    public bool IsVisible => isVisible;
}