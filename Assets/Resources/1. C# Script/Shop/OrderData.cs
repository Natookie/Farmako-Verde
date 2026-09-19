using UnityEngine;

[CreateAssetMenu(fileName = "New Order Data", menuName = "Order System/Order Data")]
public class OrderData : ScriptableObject
{
    [Header("ORDER INFO")]
    [SerializeField] private string orderName;
    [SerializeField] private string orderDescription;
    [SerializeField] private Sprite orderSprite;
    [SerializeField] private int orderPrice;

    public string OrderName => orderName;
    public string OrderDescription => orderDescription;
    public Sprite OrderSprite => orderSprite;
    public int OrderPrice => orderPrice;

    public void SetOrderData(string name, string description, Sprite sprite, int price){
        orderName = name;
        orderDescription = description;
        orderSprite = sprite;
        orderPrice = price;
    }
}