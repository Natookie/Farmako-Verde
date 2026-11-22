using UnityEngine;
using NaughtyAttributes;

public class CraftingSystem : MonoBehaviour
{
    public static CraftingSystem Instance {get; private set;}

    [Header("QUICK DEBUG")]
    [SerializeField] private bool enableDebugTool = true;
    [ShowIf("enableDebugTool")][SerializeField] private ItemData itemToCraft;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }
    }

    public bool Craft(ItemData itemToCraft){
        if(itemToCraft == null){
            Debug.LogWarning("Cannot craft: item is null!");
            return false;
        }

        if(itemToCraft.recipe.Count == 0){
            Debug.LogWarning($"{itemToCraft.itemName} has no recipe!");
            return false;
        }

        if(!itemToCraft.CanCraft()){
            Debug.Log($"Cannot craft {itemToCraft.itemName}: missing ingredients!");
            return false;
        }

        foreach(IngredientRequirement req in itemToCraft.recipe){
            InventoryManager.Instance.RemoveItem(req.ingredient.itemName, req.amount);
        }

        InventoryManager.Instance.AddItem(itemToCraft.itemName, 1);
        Debug.Log($"Crafted {itemToCraft.itemName}!");
        return true;
    }

    [Button("Craft (Debug)", EButtonEnableMode.Always)]
    public void DebugCraft(){
        if(!enableDebugTool) return;
        if(itemToCraft == null) return;
        Craft(itemToCraft);
    }
}