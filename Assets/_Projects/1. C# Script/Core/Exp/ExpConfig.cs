using System;
using System.Collections.Generic;
using UnityEngine;

public enum OrderDifficulty { Easy, Normal, Hard }

/// <summary>
/// All EXP numbers in one asset, so the designer can tune them in the Inspector.
/// Create it with: Create > Farmako Verde > Exp Config
/// </summary>
[CreateAssetMenu(fileName = "ExpConfig", menuName = "Farmako Verde/Exp Config")]
public class ExpConfig : ScriptableObject
{
    [Header("Total EXP needed for each level (index 0 = Lv 1)")]
    public int[] auraLevelExp = { 0, 40, 100, 180, 280 };
    public int[] intellectLevelExp = { 0, 40, 100, 180, 300 };

    [Header("Aura EXP: mining (given once per rock broken)")]
    public List<MineralExp> minerals = new List<MineralExp>();

    [Header("Aura EXP: monsters")]
    public List<EnemyExp> enemies = new List<EnemyExp>();

    [Header("Intellectual EXP: brewing")]
    public int brewSuccessPerPotion = 3;
    public int firstTimeRecipeBonus = 15;
    public int brewFailed = 1;

    [Header("Intellectual EXP: Order Board")]
    public int easyOrder = 10;
    public int normalOrder = 20;
    public int hardOrder = 30;
    [Tooltip("Which difficulty each potion counts as when its order is completed")]
    public List<PotionDifficulty> potionDifficulty = new List<PotionDifficulty>();

    [Serializable] public class MineralExp { public ItemData mineral; public int exp; }
    [Serializable] public class EnemyExp { public EnemyData enemy; public int exp; }
    [Serializable] public class PotionDifficulty { public ItemData potion; public OrderDifficulty difficulty; }

    public int GetMineralExp(ItemData mineral)
    {
        foreach (var m in minerals) if (m.mineral == mineral) return m.exp;
        Debug.LogWarning($"[ExpConfig] No Aura EXP set for mineral {(mineral ? mineral.name : "null")}");
        return 0;
    }

    public int GetEnemyExp(EnemyData enemy)
    {
        foreach (var e in enemies) if (e.enemy == enemy) return e.exp;
        Debug.LogWarning($"[ExpConfig] No Aura EXP set for enemy {(enemy ? enemy.name : "null")}");
        return 0;
    }

    public int GetOrderExp(OrderDifficulty difficulty)
    {
        switch (difficulty)
        {
            case OrderDifficulty.Hard: return hardOrder;
            case OrderDifficulty.Normal: return normalOrder;
            default: return easyOrder;
        }
    }

    public bool TryGetPotionDifficulty(ItemData potion, out OrderDifficulty difficulty)
    {
        foreach (var p in potionDifficulty)
            if (p.potion == potion) { difficulty = p.difficulty; return true; }
        difficulty = OrderDifficulty.Easy;
        return false;
    }
}
