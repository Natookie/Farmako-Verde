using UnityEngine;
using Nova;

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

    public event System.Action<ShopRowUI> OnConfirmClicked;

    private ItemData itemData;
    private int unitPrice;
    private int maxQty = 1;
    private int qty = 1;

    public ItemData ItemData => itemData;
    public int Quantity => qty;
    public int TotalPrice => unitPrice * qty;

    void Awake(){
        if(decrementButton != null) decrementButton.OnClick.AddListener(HandleDecrement);
        if(incrementButton != null) incrementButton.OnClick.AddListener(HandleIncrement);
        if(confirmButton != null) confirmButton.OnClick.AddListener(HandleConfirm);
    }

    void OnDestroy(){
        if(decrementButton != null) decrementButton.OnClick.RemoveListener(HandleDecrement);
        if(incrementButton != null) incrementButton.OnClick.RemoveListener(HandleIncrement);
        if(confirmButton != null) confirmButton.OnClick.RemoveListener(HandleConfirm);
        if(qtyField != null) qtyField.OnTextChanged -= HandleQtyTextChanged;
    }

    public void Setup(ItemData item, int price, int maxQuantity){
        itemData = item;
        unitPrice = price;
        maxQty = Mathf.Max(1, maxQuantity);
        qty = 1;

        if(nameText != null) nameText.Text = item != null ? item.itemName : "";
        if(itemSlot != null) itemSlot.Setup(item, null, SlotType.Inventory);

        if(qtyField != null){
            qtyField.SetFilter(CoreTextField.InputFilter.NumbersOnly);
            qtyField.SetText(qty.ToString(), notify: false);
            qtyField.OnTextChanged -= HandleQtyTextChanged;
            qtyField.OnTextChanged += HandleQtyTextChanged;
            qtyField.OnFocused -= HandleQtyFocused;
            qtyField.OnFocused += HandleQtyFocused;
            qtyField.OnBlurred -= HandleQtyBlurred;
            qtyField.OnBlurred += HandleQtyBlurred;
        }

        RefreshPrice();
    }

    void HandleQtyFocused(){
        if(qtyField != null) qtyField.SetText("", notify: false);
    }

    void HandleQtyBlurred() => ApplyQtyText();
    void HandleQtyTextChanged(string text){
        if(string.IsNullOrEmpty(text)) return;
        RefreshPricePreview();
    }

    void ApplyQtyText(){
        if(qtyField == null) return;

        int parsed;
        if(!int.TryParse(qtyField.Text, out parsed)) parsed = qty;
        parsed = Mathf.Clamp(parsed, 1, maxQty);
        SetQty(parsed);
    }

    void HandleDecrement(){
        CommitPendingQty();
        SetQty(qty - 1);
    }

    void HandleIncrement(){
        CommitPendingQty();
        SetQty(qty + 1);
    }

    void HandleConfirm(){
        CommitPendingQty();
        OnConfirmClicked?.Invoke(this);
    }

    void CommitPendingQty(){
        if(qtyField != null) ApplyQtyText();
    }

    void SetQty(int value){
        qty = Mathf.Clamp(value, 1, maxQty);

        if(qtyField != null && qtyField.Text != qty.ToString())
            qtyField.SetText(qty.ToString(), notify: false);

        RefreshPrice();
    }

    void RefreshPricePreview(){
        int parsed;
        int preview = int.TryParse(qtyField.Text, out parsed) ? Mathf.Clamp(parsed, 1, maxQty) : 1;
        if(totalPriceText != null) totalPriceText.Text = (unitPrice * preview).ToString();
    }

    void RefreshPrice(){
        if(totalPriceText != null) totalPriceText.Text = TotalPrice.ToString();
    }
}