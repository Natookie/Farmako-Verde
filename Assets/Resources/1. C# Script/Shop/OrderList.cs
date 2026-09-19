using UnityEngine;
using Nova;

public class OrderList : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] private TextBlock customerName;
    [SerializeField] private TextBlock customerItem;
    [SerializeField] private TextBlock priceText;
    
    [Header("COMPLETE BUTTON")]
    [SerializeField] private UIBlock2D completeButton;
    
    private ItemData itemData;
    private OrderBoard orderBoard;
    private int price;

    void Awake(){
        if(completeButton != null)
            completeButton.AddGestureHandler<Gesture.OnClick>(OnCompleteClick);
    }

    public void SetOrderItem(string name, string item, float price){
        customerName.Text = name;
        customerItem.Text = item;
        priceText.Text = "$" + price.ToString("F2");
        this.price = Mathf.RoundToInt(price);
    }

    public void SetOrderData(ItemData data, OrderBoard board){
        itemData = data;
        orderBoard = board;
    }

    public int GetPrice() => price;
    public string OrderName => itemData != null ? itemData.itemName : customerItem.Text;

    void OnCompleteClick(Gesture.OnClick evt){
        if(orderBoard != null) orderBoard.CompleteOrder(this);
        else Debug.LogWarning("OrderBoard reference is null!");
    }
}