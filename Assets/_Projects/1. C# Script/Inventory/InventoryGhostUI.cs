using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Nova;
using TMPro;

public class InventoryGhostUI : MonoBehaviour
{
    public static InventoryGhostUI Instance { get; private set; }

    [SerializeField] private Canvas parentCanvas;
    [SerializeField] private RectTransform rect;
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text quantityText;
    [SerializeField] private Vector2 offset = Vector2.zero;
    [SerializeField] private Color dimColor = new Color(1f, 1f, 1f, 0.6f);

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
        if(!isVisible) return;
        SnapToMouse();
    }

    void SnapToMouse(){
        if(rect == null) return;
        if(Mouse.current == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rect.parent as RectTransform,
            Mouse.current.position.ReadValue(),
            parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? parentCanvas.worldCamera : null,
            out Vector2 localPoint
        );

        rect.anchoredPosition = localPoint + offset;
    }

    public void Show(Sprite icon, int quantity){
        if(iconImage != null){
            iconImage.sprite = icon;
            iconImage.color = dimColor;
            iconImage.raycastTarget = false;
        }

        if(quantityText != null){
            quantityText.text = quantity.ToString();
            quantityText.raycastTarget = false;
        }

        SnapToMouse();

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