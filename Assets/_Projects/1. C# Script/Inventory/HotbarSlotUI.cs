using UnityEngine;
using Nova;

[RequireComponent(typeof(CoreButton))]
public class HotbarSlotUI : MonoBehaviour
{
    [Header("MODE")]
    [SerializeField] private bool isToolBar = false;
    [SerializeField] private int index = 0;

    [Header("REFERENCES")]
    [SerializeField] private CoreButton coreButton;

    public bool IsToolBar => isToolBar;
    public int Index => index;
    public CoreButton CoreButton => coreButton;

    void Awake(){
        if(coreButton == null) coreButton = GetComponent<CoreButton>();
    }

    void OnEnable(){
        if(coreButton != null) coreButton.OnClicked += HandleClicked;
    }

    void OnDisable(){
        if(coreButton != null) coreButton.OnClicked -= HandleClicked;
    }

    void HandleClicked(){
        if(InventoryDragManager.Instance != null) InventoryDragManager.Instance.HandleHotbarSlotClicked(this);
    }

    public void SetIndex(int value) => index = value;
}