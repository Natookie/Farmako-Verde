using UnityEngine;
using Nova;
using NaughtyAttributes;
using System.Collections;

[RequireComponent(typeof(UIBlock2D))]
public class ShopRowUI : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private ItemSlotUI itemSlot;
    [SerializeField] private TextBlock nameText;
    [SerializeField] private TextBlock totalPriceText;
    [SerializeField] private CoreTextField qtyField;
    [SerializeField] private CoreButton decrementButton;
    [SerializeField] private CoreButton incrementButton;
    [SerializeField] private CoreButton confirmButton;

    [Header("BUTTON CONFIG")]
    [SerializeField] private string buyLabel = "Buy";
    [SerializeField] private Sprite buySprite;
    [Space(10)]
    [SerializeField] private string sellLabel = "Sell";
    [SerializeField] private Sprite sellSprite;

    [Header("HOLD REPEAT")]
    [SerializeField] private float holdInitialDelay = 0.4f;
    [SerializeField] private float holdRepeatRate = 0.1f;

    public event System.Action<ShopRowUI> OnConfirmClicked;

    private ItemData itemData;
    private int unitPrice;
    private int maxQty = 1;
    private int qty = 1;
    private bool isSell;

    private Coroutine holdRoutine;
    private bool isHolding;

    public ItemData ItemData => itemData;
    public int MaxQty => maxQty;
    public int UnitPrice => unitPrice;
    public int Quantity => qty;
    public int TotalPrice => unitPrice * qty;

    void Awake(){
        if(decrementButton != null){
            decrementButton.OnClick.AddListener(HandleDecrement);
            decrementButton.ContainerBlock.AddGestureHandler<Gesture.OnPress>(HandleDecrementPress);
            decrementButton.ContainerBlock.AddGestureHandler<Gesture.OnRelease>(HandleDecrementRelease);
        }

        if(incrementButton != null){
            incrementButton.OnClick.AddListener(HandleIncrement);
            incrementButton.ContainerBlock.AddGestureHandler<Gesture.OnPress>(HandleIncrementPress);
            incrementButton.ContainerBlock.AddGestureHandler<Gesture.OnRelease>(HandleIncrementRelease);
        }

        if(confirmButton != null) confirmButton.OnClick.AddListener(HandleConfirm);

        if(qtyField != null){
            qtyField.OnTextChanged += HandleQtyTextChanged;
            qtyField.OnFocused += HandleQtyFocused;
            qtyField.OnBlurred += HandleQtyBlurred;
        }
    }

    void OnDestroy(){
        if(decrementButton != null) decrementButton.OnClick.RemoveListener(HandleDecrement);
        if(incrementButton != null) incrementButton.OnClick.RemoveListener(HandleIncrement);
        if(confirmButton != null) confirmButton.OnClick.RemoveListener(HandleConfirm);

        if(qtyField != null){
            qtyField.OnTextChanged -= HandleQtyTextChanged;
            qtyField.OnFocused -= HandleQtyFocused;
            qtyField.OnBlurred -= HandleQtyBlurred;
        }

        StopHold();
    }

    void OnDisable(){
        StopHold();
    }

    public void Setup(ItemData item, int price, int maxQuantity, bool sellRow){
        itemData = item;
        unitPrice = price;
        maxQty = Mathf.Max(1, maxQuantity);
        isSell = sellRow;
        qty = 1;

        StopHold();

        if(nameText != null) nameText.Text = item != null ? item.itemName : "";

        if(itemSlot != null){
            if(isSell && item != null){
                itemSlot.Setup(item, new InventorySaveData{ itemName = item.itemName, quantity = maxQty }, SlotType.Inventory);
                itemSlot.SetCountVisibility(CountVisibility.Always);
                itemSlot.SetCountText(maxQty.ToString());
            }
            else{
                itemSlot.Setup(item, null, SlotType.Inventory);
                itemSlot.SetCountVisibility(CountVisibility.Never);
            }
        }

        if(confirmButton != null){
            confirmButton.Text = isSell ? sellLabel : buyLabel;
            confirmButton.SetIcon(isSell ? sellSprite : buySprite);
        }

        if(qtyField != null){
            qtyField.SetFilter(CoreTextField.InputFilter.NumbersOnly);
            qtyField.SetText(qty.ToString(), notify: false);
        }

        RefreshPrice();
        RefreshConfirmState();
    }

    void HandleDecrement(){
        SetQty(qty - 1);
    }

    void HandleIncrement(){
        SetQty(qty + 1);
    }

    void HandleConfirm(){
        if(qtyField != null) ApplyQtyText();
        OnConfirmClicked?.Invoke(this);
    }

    void HandleDecrementPress(Gesture.OnPress evt){
        if(decrementButton == null || !decrementButton.IsInteractable) return;
        StartHold(-1);
    }

    void HandleDecrementRelease(Gesture.OnRelease evt){
        StopHold();
    }

    void HandleIncrementPress(Gesture.OnPress evt){
        if(incrementButton == null || !incrementButton.IsInteractable) return;
        StartHold(1);
    }

    void HandleIncrementRelease(Gesture.OnRelease evt){
        StopHold();
    }

    void StartHold(int direction){
        StopHold();
        isHolding = true;
        holdRoutine = StartCoroutine(HoldRepeatRoutine(direction));
    }

    void StopHold(){
        isHolding = false;
        if(holdRoutine != null){
            StopCoroutine(holdRoutine);
            holdRoutine = null;
        }
    }

    IEnumerator HoldRepeatRoutine(int direction){
        yield return new WaitForSecondsRealtime(holdInitialDelay);

        while(isHolding){
            if(direction < 0) SetQty(qty - 1);
            else SetQty(qty + 1);

            yield return new WaitForSecondsRealtime(holdRepeatRate);
        }

        holdRoutine = null;
    }

    void HandleQtyFocused(){
        if(qtyField != null) qtyField.SetText("", notify: false);
    }

    void HandleQtyBlurred(){
        ApplyQtyText();
    }

    void HandleQtyTextChanged(string text){
        if(string.IsNullOrEmpty(text)) return;
        int parsed;
        if(!int.TryParse(text, out parsed)) return;

        int preview = Mathf.Clamp(parsed, 1, maxQty);
        if(totalPriceText != null) totalPriceText.Text = (unitPrice * preview).ToString();
    }

    void ApplyQtyText(){
        if(qtyField == null) return;

        int parsed;
        if(!int.TryParse(qtyField.Text, out parsed)) parsed = qty;
        SetQty(parsed);
    }

    public void SetQty(int value){
        qty = Mathf.Clamp(value, 1, maxQty);

        if(qtyField != null && qtyField.Text != qty.ToString())
            qtyField.SetText(qty.ToString(), notify: false);

        RefreshPrice();
        RefreshConfirmState();
    }

    public void SetMaxQty(int value){
        maxQty = Mathf.Max(1, value);
        if(qty > maxQty) SetQty(maxQty);

        if(isSell && itemSlot != null) itemSlot.SetCountText(maxQty.ToString());

        RefreshConfirmState();
    }

    void RefreshPrice(){
        if(totalPriceText != null) totalPriceText.Text = TotalPrice.ToString();
    }

    void RefreshConfirmState(){
        if(confirmButton == null) return;

        bool canConfirm;
        if(isSell) canConfirm = itemData != null && maxQty > 0;
        else canConfirm = itemData != null && GameManager.Instance != null && GameManager.Instance.bicol >= TotalPrice;

        confirmButton.SetInteractable(canConfirm);
    }
}