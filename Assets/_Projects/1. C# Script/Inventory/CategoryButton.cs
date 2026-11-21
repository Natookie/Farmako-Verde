using UnityEngine;
using Nova;

public class CategoryButton : MonoBehaviour
{
    [Header("REFERENCES")]
    [SerializeField] InventoryUI inventoryUI;
    [SerializeField] private ItemCategory categoryType;
    private UIBlock2D self;

    void Awake(){
        self = GetComponent<UIBlock2D>();
        if(self == null){
            Debug.LogWarning("Object missing UIBlock2D");
            return;
        }

        self.AddGestureHandler<Gesture.OnClick>(OnClick);
    }

    void OnClick(Gesture.OnClick evt) => inventoryUI.SetCategory(categoryType);
}

