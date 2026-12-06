using UnityEngine;
using UnityEngine.InputSystem;
using NaughtyAttributes;

public class InventoryDebugTools : MonoBehaviour
{
    [Header("SETTINGS")]
    [SerializeField] private bool enableShortcuts = true;
    [SerializeField] private int addAllQuantity = 5;

    [Header("QUICK DEBUG")]
    [ReadOnly] public int addAllCount;

    void Update(){
        if(!enableShortcuts) return;
        if(Keyboard.current == null) return;

        if(Keyboard.current.backspaceKey.wasPressedThisFrame) AddAllItems();
    }

    void AddAllItems(){
        if(InventoryManager.Instance == null){
            Debug.LogWarning("InventoryDebugTools: InventoryManager not found.");
            return;
        }

        InventoryManager.Instance.DebugAddAllItems(addAllQuantity);
        addAllCount++;
    }
}