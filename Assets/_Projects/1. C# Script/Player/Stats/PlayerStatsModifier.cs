using UnityEngine;

[CreateAssetMenu(fileName = "Stat Modifier", menuName = "Game/Stat Modifier")]
public class PlayerStatModifier : ScriptableObject
{
    [Header("HEALTH")]
    public float flatMaxHealth;
    public float percentMaxHealth;
    public float flatDefend;
    public float percentDefend;

    [Header("OFFENSE")]
    public float flatDamage;
    public float percentDamage;
    public float flatAttackSpeed;
    public float percentAttackSpeed;
    public float flatCritRate;
    public float percentCritRate;
    public float flatCritDamage;
    public float percentCritDamage;

    [Header("MOVEMENT")]
    public float flatRunSpeed;
    public float percentRunSpeed;
    public float flatSprintSpeed;
    public float percentSprintSpeed;
    public float flatDashSpeed;
    public float percentDashSpeed;

    [Header("RANGED")]
    public float flatBaseFireCooldown;
    public float percentBaseFireCooldown;

    [Header("STAMINA")]
    public float flatMaxStamina;
    public float percentMaxStamina;
    public float flatDashCost;
    public float percentDashCost;
    public float flatSprintDrainRate;
    public float percentSprintDrainRate;
    public float flatRegenRate;
    public float percentRegenRate;
    public float flatRegenDelay;
    public float percentRegenDelay;
}