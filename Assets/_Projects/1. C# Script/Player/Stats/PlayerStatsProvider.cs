using UnityEngine;
using System;
using System.Collections.Generic;
using NaughtyAttributes;

public class PlayerStatsProvider : MonoBehaviour
{
    public static PlayerStatsProvider Instance {get; private set;}

    [Header("QUICK DEBUG")]
    [ReadOnly] public List<string> equippedItems = new List<string>();

    public event Action OnStatsChanged;

    public PlayerStats Stats => runtimeStats;

    private PlayerStats runtimeStats;
    private List<PlayerStatModifier> activeModifiers = new List<PlayerStatModifier>();
    private PlayerStatModifier petModifier;
    private string petModifierItemName;
    private PlayerExp playerExp;

    void Awake(){
        if(Instance == null) Instance = this;
        else{
            Destroy(gameObject);
            return;
        }

        playerExp = GetComponent<PlayerExp>();
        runtimeStats = ScriptableObject.CreateInstance<PlayerStats>();
        Recalculate();
    }

    public void Recalculate(){
        PlayerStats baseStats = GameAssets.Instance != null ? GameAssets.Instance.playerStats : null;

        if(baseStats == null){
            Debug.LogWarning("PlayerStats base is not assigned!");
            return;
        }

        float flatMaxHealth = 0f, percentMaxHealth = 0f;
        float flatDefend = 0f, percentDefend = 0f;
        float flatDamage = 0f, percentDamage = 0f;
        float flatAttackSpeed = 0f, percentAttackSpeed = 0f;
        float flatCritRate = 0f, percentCritRate = 0f;
        float flatCritDamage = 0f, percentCritDamage = 0f;
        float flatRunSpeed = 0f, percentRunSpeed = 0f;
        float flatSprintSpeed = 0f, percentSprintSpeed = 0f;
        float flatDashSpeed = 0f, percentDashSpeed = 0f;
        float flatBaseFireCooldown = 0f, percentBaseFireCooldown = 0f;
        float flatMaxStamina = 0f, percentMaxStamina = 0f;
        float flatDashCost = 0f, percentDashCost = 0f;
        float flatSprintDrainRate = 0f, percentSprintDrainRate = 0f;
        float flatRegenRate = 0f, percentRegenRate = 0f;
        float flatRegenDelay = 0f, percentRegenDelay = 0f;

        List<PlayerStatModifier> allModifiers = new List<PlayerStatModifier>(activeModifiers);
        if(petModifier != null) allModifiers.Add(petModifier);

        foreach(PlayerStatModifier mod in allModifiers){
            if(mod == null) continue;

            flatMaxHealth += mod.flatMaxHealth;           percentMaxHealth += mod.percentMaxHealth;
            flatDefend += mod.flatDefend;                  percentDefend += mod.percentDefend;
            flatDamage += mod.flatDamage;                  percentDamage += mod.percentDamage;
            flatAttackSpeed += mod.flatAttackSpeed;        percentAttackSpeed += mod.percentAttackSpeed;
            flatCritRate += mod.flatCritRate;              percentCritRate += mod.percentCritRate;
            flatCritDamage += mod.flatCritDamage;          percentCritDamage += mod.percentCritDamage;
            flatRunSpeed += mod.flatRunSpeed;              percentRunSpeed += mod.percentRunSpeed;
            flatSprintSpeed += mod.flatSprintSpeed;        percentSprintSpeed += mod.percentSprintSpeed;
            flatDashSpeed += mod.flatDashSpeed;            percentDashSpeed += mod.percentDashSpeed;
            flatBaseFireCooldown += mod.flatBaseFireCooldown;  percentBaseFireCooldown += mod.percentBaseFireCooldown;
            flatMaxStamina += mod.flatMaxStamina;          percentMaxStamina += mod.percentMaxStamina;
            flatDashCost += mod.flatDashCost;              percentDashCost += mod.percentDashCost;
            flatSprintDrainRate += mod.flatSprintDrainRate; percentSprintDrainRate += mod.percentSprintDrainRate;
            flatRegenRate += mod.flatRegenRate;            percentRegenRate += mod.percentRegenRate;
            flatRegenDelay += mod.flatRegenDelay;          percentRegenDelay += mod.percentRegenDelay;
        }

        float levelMaxHealth = playerExp != null ? playerExp.LevelHealthPercentBonus : 0f;
        float levelDefend = playerExp != null ? playerExp.LevelDefendPercentBonus : 0f;
        float levelDamage = playerExp != null ? playerExp.LevelDamagePercentBonus : 0f;

        runtimeStats.maxHealth = (baseStats.maxHealth + flatMaxHealth) * (1f + percentMaxHealth + levelMaxHealth);
        runtimeStats.defend = (baseStats.defend + flatDefend) * (1f + percentDefend + levelDefend);
        runtimeStats.damage = (baseStats.damage + flatDamage) * (1f + percentDamage + levelDamage);
        runtimeStats.attackSpeed = (baseStats.attackSpeed + flatAttackSpeed) * (1f + percentAttackSpeed);
        runtimeStats.critRate = (baseStats.critRate + flatCritRate) * (1f + percentCritRate);
        runtimeStats.critDamage = (baseStats.critDamage + flatCritDamage) * (1f + percentCritDamage);
        runtimeStats.runSpeed = (baseStats.runSpeed + flatRunSpeed) * (1f + percentRunSpeed);
        runtimeStats.sprintSpeed = (baseStats.sprintSpeed + flatSprintSpeed) * (1f + percentSprintSpeed);
        runtimeStats.dashSpeed = (baseStats.dashSpeed + flatDashSpeed) * (1f + percentDashSpeed);
        runtimeStats.baseFireCooldown = (baseStats.baseFireCooldown + flatBaseFireCooldown) * (1f + percentBaseFireCooldown);
        runtimeStats.maxStamina = (baseStats.maxStamina + flatMaxStamina) * (1f + percentMaxStamina);
        runtimeStats.dashCost = (baseStats.dashCost + flatDashCost) * (1f + percentDashCost);
        runtimeStats.sprintDrainRate = (baseStats.sprintDrainRate + flatSprintDrainRate) * (1f + percentSprintDrainRate);
        runtimeStats.regenRate = (baseStats.regenRate + flatRegenRate) * (1f + percentRegenRate);
        runtimeStats.regenDelay = (baseStats.regenDelay + flatRegenDelay) * (1f + percentRegenDelay);

        OnStatsChanged?.Invoke();
    }

    public void SetEquipment(List<PlayerStatModifier> modifiers, List<string> itemNames){
        activeModifiers.Clear();
        equippedItems.Clear();
        petModifier = null;
        petModifierItemName = null;

        if(modifiers != null){
            foreach(PlayerStatModifier mod in modifiers)
                if(mod != null) activeModifiers.Add(mod);
        }

        if(itemNames != null){
            foreach(string name in itemNames)
                if(!string.IsNullOrEmpty(name)) equippedItems.Add(name);
        }

        Recalculate();
    }

    public void AddModifier(PlayerStatModifier modifier, string itemName){
        if(modifier == null) return;
        activeModifiers.Add(modifier);
        if(!string.IsNullOrEmpty(itemName)) equippedItems.Add(itemName);
        Recalculate();
    }

    public void RemoveModifier(string itemName){
        if(string.IsNullOrEmpty(itemName)) return;

        activeModifiers.RemoveAll(m => m == null);
        equippedItems.Remove(itemName);

        if(petModifierItemName == itemName){
            petModifier = null;
            petModifierItemName = null;
        }

        Recalculate();
    }

    public void SetPetModifier(PlayerStatModifier modifier, string itemName){
        if(!string.IsNullOrEmpty(petModifierItemName))
            equippedItems.RemoveAll(n => n == petModifierItemName);

        petModifier = modifier;
        petModifierItemName = itemName;

        if(modifier != null && !string.IsNullOrEmpty(itemName))
            equippedItems.Add(itemName);

        Recalculate();
    }

    public void ClearPetModifier(){
        if(!string.IsNullOrEmpty(petModifierItemName))
            equippedItems.RemoveAll(n => n == petModifierItemName);

        petModifier = null;
        petModifierItemName = null;

        Recalculate();
    }

    public List<string> GetEquippedItems() => new List<string>(equippedItems);
}