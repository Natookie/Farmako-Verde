using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Order Database", menuName = "Order System/Order Database")]
public class OrderDatabase : ScriptableObject
{
    [Header("ORDER DATABASE")]
    [SerializeField] private List<OrderData> orders;

    public List<OrderData> Orders => orders;

    public OrderData GetOrder(int index){
        if(index >= 0 && index < orders.Count) return orders[index];
        return null;
    }

    public OrderData GetOrderByName(string name){
        return orders.Find(order => order.OrderName == name);
    }

    public int GetOrderPrice(int index){
        OrderData order = GetOrder(index);
        return order != null ? order.OrderPrice : 0;
    }

    public int GetOrderPrice(string name){
        OrderData order = GetOrderByName(name);
        return order != null ? order.OrderPrice : 0;
    }

    public void AddOrder(OrderData order){
        if(!orders.Contains(order)) orders.Add(order);
    }

    public void RemoveOrder(OrderData order){
        if(orders.Contains(order)) orders.Remove(order);
    }
}