using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Customer Database", menuName = "Order System/Customer Database")]
public class CustomerDatabase : ScriptableObject
{
    [Header("CUSTOMER DATABASE")]
    [SerializeField] private List<string> customerNames;

    public List<string> CustomerNames => customerNames;
    public int Count => customerNames != null ? customerNames.Count : 0;

    public string GetRandomName(){
        if(customerNames == null || customerNames.Count == 0) return "Customer";
        int index = Random.Range(0, customerNames.Count);
        string name = customerNames[index];
        return string.IsNullOrEmpty(name) ? "Customer" : name;
    }

    public bool HasName(string name){
        if(customerNames == null || string.IsNullOrEmpty(name)) return false;
        return customerNames.Contains(name);
    }
}