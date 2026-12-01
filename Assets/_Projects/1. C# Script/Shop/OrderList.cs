using UnityEngine;
using Nova;

public class OrderList : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private TextBlock customerName;
    [SerializeField] private TextBlock customerItem;
    [SerializeField] private TextBlock priceText;
    [SerializeField] private UIBlock2D itemIcon;

    [Header("BUTTONS")]
    [SerializeField] private CoreButton completeButton;
    [SerializeField] private CoreButton trashButton;

    private ItemData itemData;
    private OrderBoard orderBoard;
    private int price;
    private string storedCustomerName;
    private string storedItemName;
    private Sprite storedIcon;

    void Awake(){
        if(completeButton != null)
            completeButton.OnClicked += OnCompleteClicked;

        if(trashButton != null)
            trashButton.OnClicked += OnTrashClicked;
    }

    void OnEnable(){
        if(InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged += RefreshButtonStates;

        RefreshButtonStates();
    }

    void OnDisable(){
        if(InventoryManager.Instance != null)
            InventoryManager.Instance.OnInventoryChanged -= RefreshButtonStates;
    }

    void OnDestroy(){
        if(completeButton != null)
            completeButton.OnClicked -= OnCompleteClicked;

        if(trashButton != null)
            trashButton.OnClicked -= OnTrashClicked;
    }

    public void SetOrderItem(string name, string item, float price, Sprite icon){
        storedCustomerName = name;
        storedItemName = item;
        storedIcon = icon;

        customerName.Text = name;
        customerItem.Text = item;
        priceText.Text = "$" + price.ToString("F2");

        if(itemIcon != null && icon != null) itemIcon.SetImage(icon);

        this.price = Mathf.RoundToInt(price);

        RefreshButtonStates();
    }

    public void SetOrderData(ItemData data, OrderBoard board){
        itemData = data;
        orderBoard = board;

        if(itemData != null) storedItemName = itemData.itemName;

        RefreshButtonStates();
    }

    void RefreshButtonStates(){
        if(completeButton == null) return;

        bool hasItem = !string.IsNullOrEmpty(storedItemName)
            && InventoryManager.Instance != null
            && InventoryManager.Instance.HasItem(storedItemName, 1);

        completeButton.SetInteractable(hasItem);
    }

    void OnCompleteClicked(){
        if(orderBoard == null){
            Debug.LogWarning("OrderBoard reference is null!");
            return;
        }

        orderBoard.CompleteOrder(this);
    }

    void OnTrashClicked(){
        if(orderBoard == null){
            Debug.LogWarning("OrderBoard reference is null!");
            return;
        }

        orderBoard.DiscardOrder(this);
    }

    public int GetPrice() => price;
    public string CustomerName => storedCustomerName;
    public string OrderName => !string.IsNullOrEmpty(storedItemName) ? storedItemName : customerItem.Text;
    public Sprite ItemIcon => storedIcon;
}