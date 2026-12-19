#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

public static class ItemTierCalculator
{
    public static ItemTier ComputeFromRecipe(ItemData item){
        if(item == null) return ItemTier.Common;
        if(item.recipe == null || item.recipe.Count == 0) return item.tier;

        ItemTierTable table = FindTierTable();
        if(table == null){
            Debug.LogWarning($"ItemTierCalculator: no ItemTierTable found in project. Tier for '{item.name}' unchanged.");
            return item.tier;
        }

        int totalPoints = 0;

        foreach(IngredientRequirement req in item.recipe){
            if(req.ingredient == null) continue;

            int points = table.GetPoints(req.ingredient.tier);
            totalPoints += points * Mathf.Max(1, req.amount);
        }

        return table.GetTierFromPoints(totalPoints);
    }

    static ItemTierTable FindTierTable(){
        string[] guids = AssetDatabase.FindAssets("t:ItemTierTable");
        if(guids.Length == 0) return null;

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        return AssetDatabase.LoadAssetAtPath<ItemTierTable>(path);
    }
}
#endif