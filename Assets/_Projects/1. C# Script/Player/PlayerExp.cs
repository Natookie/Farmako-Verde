using UnityEngine;
using NaughtyAttributes;

public enum ExpSource { Generic, Kill, Harvest, Brew, Order }
public enum ExpChangeKind { Gain, LevelReset, Load }

[RequireComponent(typeof(PlayerStatsProvider))]
public class PlayerExp : MonoBehaviour
{
    [Header("LEVEL")]
    [SerializeField] private int startLevel = 1;

    [Header("EXP CURVE")]
    [SerializeField] private float expBase = 0f;
    [SerializeField] private float expPerLevel = 1f;
    [SerializeField] private int spikeEvery = 21;
    [SerializeField] private float spikeMultiplierPerZone = 0.5f;

    [Header("STAT GROWTH PER LEVEL")]
    [SerializeField] private float healthPercentPerLevel = 0.05f;
    [SerializeField] private float defendPercentPerLevel = 0.02f;
    [SerializeField] private float damagePercentPerLevel = 0.05f;

    [Header("DEBUG")]
    [SerializeField] private bool enableDebug = true;
    [ShowIf("enableDebug")][SerializeField] private ExpSource debugExpSource = ExpSource.Generic;
    [ShowIf("enableDebug")][SerializeField] private float debugExpAmount = 10f;

    [Header("QUICK DEBUG")]
    [ReadOnly] public int level;
    [ReadOnly] public float currentExp;
    [ReadOnly] public float expToNext;
    [ReadOnly] public float expProgress01;

    public event System.Action<float, float, ExpChangeKind> OnExpChanged;
    public event System.Action<int> OnLevelUp;
    public event System.Action<int> OnLevelChanged;

    public int Level => level;
    public float CurrentExp => currentExp;
    public float ExpToNext => expToNext;
    public float ExpProgress01 => expProgress01;

    public float LevelHealthPercentBonus => healthPercentPerLevel * (level - 1);
    public float LevelDefendPercentBonus => defendPercentPerLevel * (level - 1);
    public float LevelDamagePercentBonus => damagePercentPerLevel * (level - 1);

    private PlayerStatsProvider statsProvider;

    void Awake(){
        statsProvider = GetComponent<PlayerStatsProvider>();
        level = Mathf.Max(1, startLevel);
        currentExp = 0f;
        RecalculateRequirement();
    }

    void Start(){
        if(statsProvider != null) statsProvider.Recalculate();
        OnLevelChanged?.Invoke(level);
        OnExpChanged?.Invoke(currentExp, expToNext, ExpChangeKind.Load);
    }

    public void AddExp(float amount, ExpSource source = ExpSource.Generic){
        if(amount <= 0f) return;

        currentExp += amount;

        while(currentExp >= expToNext){
            OnExpChanged?.Invoke(expToNext, expToNext, ExpChangeKind.Gain);

            float leftover = currentExp - expToNext;
            currentExp = 0f;
            OnExpChanged?.Invoke(0f, expToNext, ExpChangeKind.LevelReset);

            LevelUp();
            RecalculateRequirement();

            currentExp = leftover;
            expProgress01 = expToNext > 0f ? Mathf.Clamp01(currentExp / expToNext) : 0f;
            OnExpChanged?.Invoke(currentExp, expToNext, ExpChangeKind.Gain);
        }

        expProgress01 = expToNext > 0f ? Mathf.Clamp01(currentExp / expToNext) : 0f;
        OnExpChanged?.Invoke(currentExp, expToNext, ExpChangeKind.Gain);
    }

    public void LevelUp(){
        level++;
        OnLevelUp?.Invoke(level);
        OnLevelChanged?.Invoke(level);
        if(statsProvider != null) statsProvider.Recalculate();
    }

    void RecalculateRequirement(){
        expToNext = ComputeExpToNext(level);
        expProgress01 = expToNext > 0f ? Mathf.Clamp01(currentExp / expToNext) : 0f;
    }

    float ComputeExpToNext(int forLevel){
        int spikeCount = spikeEvery > 0 ? forLevel / spikeEvery : 0;
        float spikeMultiplier = 1f + spikeMultiplierPerZone * spikeCount;
        float baseCost = expBase + expPerLevel * forLevel;
        return Mathf.Max(1f, baseCost * spikeMultiplier);
    }

    public PlayerExpSave ToSave(){
        return new PlayerExpSave{
            level = level,
            currentExp = currentExp
        };
    }

    public void FromSave(PlayerExpSave save){
        level = Mathf.Max(1, save.level);
        currentExp = Mathf.Max(0f, save.currentExp);
        RecalculateRequirement();
        if(statsProvider != null) statsProvider.Recalculate();
        OnLevelChanged?.Invoke(level);
        OnExpChanged?.Invoke(currentExp, expToNext, ExpChangeKind.Load);
    }

    #region DEBUG
    [Button("Add EXP", EButtonEnableMode.Playmode)]
    void DebugAddExp(){
        if(!enableDebug) return;
        AddExp(debugExpAmount, debugExpSource);
    }

    [Button("Level Up", EButtonEnableMode.Playmode)]
    void DebugLevelUp(){
        if(!enableDebug) return;
        LevelUp();
        RecalculateRequirement();
        OnExpChanged?.Invoke(currentExp, expToNext, ExpChangeKind.Gain);
    }

    [Button("Reset EXP", EButtonEnableMode.Playmode)]
    void DebugResetExp(){
        if(!enableDebug) return;
        level = Mathf.Max(1, startLevel);
        currentExp = 0f;
        RecalculateRequirement();
        if(statsProvider != null) statsProvider.Recalculate();
        OnLevelChanged?.Invoke(level);
        OnExpChanged?.Invoke(currentExp, expToNext, ExpChangeKind.Load);
    }
    #endregion
}