using UnityEngine;

[CreateAssetMenu(fileName = "Player Stats", menuName = "Game/Player Stats")]
public class PlayerStats : ScriptableObject
{
    [Header("HEALTH")]
    public float maxHealth = 100f;
    public float defend = 10f;

    [Header("OFFENSE")]
    public float damage = 10f;
    public float attackSpeed = 1f;
    public float critRate = 0.1f;
    public float critDamage = 1.5f;

    [Header("MOVEMENT")]
    public float runSpeed = 5f;
    public float sprintSpeed = 10f;
    public float dashSpeed = 15f;

    [Header("RANGED")]
    public float baseFireCooldown = 0.3f;

    [Header("STAMINA")]
    public float maxStamina = 100f;
    public float dashCost = 25f;
    public float sprintDrainRate = 15f;
    public float regenRate = 10f;
    public float regenDelay = 1f;
}