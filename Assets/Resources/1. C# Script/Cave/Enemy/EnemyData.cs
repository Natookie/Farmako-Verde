using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "Enemy Data", menuName = "Procedural/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("IDENTITY")]
    public string enemyName;
    public GameObject enemyPrefab;

    [Header("STATS")]
    public float health = 100f;
    public float damage = 10f;
    public float moveSpeed = 2f;

    [Header("RANGES")]
    public float aggroRange = 6f;
    public float attackRange = 1.5f;
    public float leashRange = 12f;

    [Header("BEHAVIORS (Evaluated in order)")]
    public EnemyBehavior[] behaviors;

    [Header("LOOT")]
    public LootTable lootTable;
}