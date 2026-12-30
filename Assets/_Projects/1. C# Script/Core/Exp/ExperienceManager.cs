using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks two EXP bars:
///  - Aura (pet): from mining and monsters. Level-ups wait until the player claims them at the shrine.
///  - Intellectual: from brewing and the Order Board. Levels up automatically.
/// Put it on one GameObject in the scene (e.g. under === MANAGER (G) ===) and assign an ExpConfig.
/// </summary>
public class ExperienceManager : MonoBehaviour
{
    public static ExperienceManager Instance { get; private set; }

    [SerializeField] private ExpConfig config;
    [Tooltip("If on, Aura levels can only be claimed after the egg has hatched.")]
    [SerializeField] private bool requirePetForAura = true;

    public int AuraExp { get; private set; }
    public int AuraLevel { get; private set; } = 1;
    public int IntellectExp { get; private set; }
    public int IntellectLevel { get; private set; } = 1;
    public bool HasPet { get; private set; }

    private readonly HashSet<ItemData> brewedRecipes = new HashSet<ItemData>();

    // UI and other systems listen to these.
    public event Action<int, int> OnAuraExpChanged;       // (total exp, amount gained)
    public event Action<int, int> OnIntellectExpChanged;  // (total exp, amount gained)
    public event Action OnAuraReadyToLevel;               // show "Pet ready to grow" icon
    public event Action<int> OnAuraLevelUp;               // new level, after claiming at the shrine
    public event Action<int> OnIntellectLevelUp;          // new level, unlock recipes here

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        if (config == null) Debug.LogError("[ExperienceManager] ExpConfig is not assigned.");
    }

    // ---------------- Hooks: call these from existing systems ----------------

    /// <summary>Call when a mining rock breaks.</summary>
    public void MineralBroken(ItemData mineral) => AddAuraExp(config.GetMineralExp(mineral));

    /// <summary>Call when an enemy dies.</summary>
    public void EnemyKilled(EnemyData enemy) => AddAuraExp(config.GetEnemyExp(enemy));

    /// <summary>Call when an order is fulfilled on the Order Board.</summary>
    public void OrderCompleted(ItemData potion)
    {
        if (!config.TryGetPotionDifficulty(potion, out var difficulty))
            Debug.LogWarning($"[ExperienceManager] No difficulty set for {(potion ? potion.name : "null")}, counted as Easy.");
        OrderCompleted(difficulty);
    }

    public void OrderCompleted(OrderDifficulty difficulty) => AddIntellectExp(config.GetOrderExp(difficulty));

    /// <summary>
    /// Call once when a brewing session ends.
    /// successCount = potions that came out; failed = the player missed at least once.
    /// </summary>
    public void BrewFinished(ItemData potion, int successCount, bool failed)
    {
        int exp = 0;
        if (successCount > 0)
        {
            exp += successCount * config.brewSuccessPerPotion;
            if (potion != null && brewedRecipes.Add(potion)) exp += config.firstTimeRecipeBonus;
        }
        else if (failed)
        {
            exp += config.brewFailed;
        }
        AddIntellectExp(exp);
    }

    /// <summary>Call when the egg hatches at the shrine.</summary>
    public void HatchPet()
    {
        HasPet = true;
        if (CanClaimAuraLevel) OnAuraReadyToLevel?.Invoke();
    }

    // ---------------- Shrine ----------------

    /// <summary>Highest Aura level the current EXP allows.</summary>
    public int AuraLevelAvailable => LevelFor(AuraExp, config.auraLevelExp);

    public bool CanClaimAuraLevel => (!requirePetForAura || HasPet) && AuraLevelAvailable > AuraLevel;

    /// <summary>
    /// Call when the player interacts with the shrine. Returns how many levels were gained (0 = not enough EXP).
    /// OnAuraLevelUp fires once per level, so Lv 3 and Lv 4 dialogs can play in order.
    /// </summary>
    public int ClaimAuraLevels()
    {
        if (!CanClaimAuraLevel) return 0;
        int target = AuraLevelAvailable;
        int gained = 0;
        while (AuraLevel < target)
        {
            AuraLevel++;
            gained++;
            OnAuraLevelUp?.Invoke(AuraLevel);
        }
        return gained;
    }

    // ---------------- Core ----------------

    public void AddAuraExp(int amount)
    {
        if (amount <= 0) return;
        bool wasReady = CanClaimAuraLevel;
        AuraExp += amount;
        OnAuraExpChanged?.Invoke(AuraExp, amount);
        if (!wasReady && CanClaimAuraLevel) OnAuraReadyToLevel?.Invoke();
    }

    public void AddIntellectExp(int amount)
    {
        if (amount <= 0) return;
        IntellectExp += amount;
        OnIntellectExpChanged?.Invoke(IntellectExp, amount);
        int newLevel = LevelFor(IntellectExp, config.intellectLevelExp);
        while (IntellectLevel < newLevel)
        {
            IntellectLevel++;
            OnIntellectLevelUp?.Invoke(IntellectLevel);
        }
    }

    // ---------------- Test buttons (right-click the component in Play mode) ----------------

    [ContextMenu("Test: +20 Intellect EXP")]
    private void TestIntellect() => AddIntellectExp(20);

    [ContextMenu("Test: +20 Aura EXP")]
    private void TestAura() => AddAuraExp(20);

    // ---------------- Helpers for UI ----------------

    /// <summary>EXP still needed for the next level, or 0 at max level.</summary>
    public int AuraExpToNext() => ExpToNext(AuraExp, AuraLevel, config.auraLevelExp);
    public int IntellectExpToNext() => ExpToNext(IntellectExp, IntellectLevel, config.intellectLevelExp);

    /// <summary>Bar fill from 0 to 1 within the current level. Aura stays at 1 while a level-up waits at the shrine.</summary>
    public float AuraProgress01() => Progress01(AuraExp, AuraLevel, config.auraLevelExp);
    public float IntellectProgress01() => Progress01(IntellectExp, IntellectLevel, config.intellectLevelExp);

    /// <summary>EXP gained inside the current level and the size of that level, e.g. 25 / 60.</summary>
    public (int current, int needed) AuraLevelExp() => LevelExp(AuraExp, AuraLevel, config.auraLevelExp);
    public (int current, int needed) IntellectLevelExp() => LevelExp(IntellectExp, IntellectLevel, config.intellectLevelExp);

    private static float Progress01(int exp, int level, int[] table)
    {
        var (current, needed) = LevelExp(exp, level, table);
        return needed <= 0 ? 1f : Mathf.Clamp01((float)current / needed);
    }

    private static (int current, int needed) LevelExp(int exp, int level, int[] table)
    {
        if (level >= table.Length) return (0, 0); // max level
        int start = table[level - 1];
        return (exp - start, table[level] - start);
    }

    private static int LevelFor(int exp, int[] table)
    {
        int level = 1;
        for (int i = 1; i < table.Length; i++)
            if (exp >= table[i]) level = i + 1;
        return level;
    }

    private static int ExpToNext(int exp, int level, int[] table)
    {
        if (level >= table.Length) return 0;
        return Mathf.Max(0, table[level] - exp);
    }
}