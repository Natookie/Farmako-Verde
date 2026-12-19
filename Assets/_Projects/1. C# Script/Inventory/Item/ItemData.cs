using UnityEngine;
using NaughtyAttributes;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New Item", menuName = "Inventory/Item Data")]
public class ItemData : ScriptableObject
{
    [Header("ITEM INFO")]
    public string itemName;
    public string itemDescription;
    public Sprite itemIcon;

    [Header("TWEAKS")]
    public ItemCategory category;
    public PlayerStatModifier statModifier;

    public ItemTier tier = ItemTier.Common;

    //Category Specific
    [Header("TOOL")]
    public ToolType toolType = ToolType.None;

    [Header("CROP")]
    public CropData cropData;

    [Header("BREW")]
    public float brewingDuration;

    [Header("EGG")]
    public float ritualDuration = 300f;
    public WeightedLootTable eggDropPool;
    //=====================

    [Header("STACKING")]
    public bool isStackable;
    public int maxStackSize = 999;

    [Header("VALUE")]
    [Tooltip("Override the tier default sell price. 0 = use tier default.")]
    public int sellPriceOverride;
    public int buyPrice;

    [Header("RECIPE (Optional)")]
    public List<IngredientRequirement> recipe = new List<IngredientRequirement>();

    [Header("QUICK DEBUG")]
    [ReadOnly] public string itemID;

    public bool HasRecipe => recipe != null && recipe.Count > 0;

    public bool CanCraft(){
        if(recipe.Count == 0) return false;

        foreach(IngredientRequirement req in recipe){
            if(req.ingredient == null) return false;
            if(!InventoryManager.Instance.HasItem(req.ingredient.itemName, req.amount)) return false;
        }
        return true;
    }

    public int GetSellPrice(ItemTierTable table){
        if(sellPriceOverride > 0) return sellPriceOverride;
        if(table == null) return 0;
        return table.GetDefaultSellPrice(tier);
    }
}

[System.Serializable]
public class IngredientRequirement
{
    public ItemData ingredient;
    public int amount = 1;
}

public enum ItemCategory
{
    All,
    Crops,
    Minerals,
    MonsterLoots,
    Potions,
    Tools,
    Eggs,
    Special
}

public enum ToolType
{
    None,
    Staff,
    Pickaxe,
    Hoe,
    WateringCan
}